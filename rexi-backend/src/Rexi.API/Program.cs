using System.Threading.RateLimiting;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using OpenTelemetry.Instrumentation.AspNetCore;
using OpenTelemetry.Trace;
using Rexi.API.Controllers;
using Rexi.API.Hubs;
using Rexi.API.Infrastructure;
using Rexi.Application;
using Rexi.Application.Common.Interfaces;
using Rexi.Infrastructure;
using Rexi.Infrastructure.Finance;
using Rexi.Infrastructure.Identity;
using Rexi.Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// 1. Log: Serilog a la consola y, con writeToProviders, también a los proveedores de .NET (Application Insights).
builder.Host.UseSerilog((context, log) => log.ReadFrom.Configuration(context.Configuration).WriteTo.Console(), writeToProviders: true);

// 1b. Telemetría: peticiones, dependencias (PostgreSQL, HTTP), excepciones y logs en Application Insights.
// Solo con APPLICATIONINSIGHTS_CONNECTION_STRING (Azure); en local y en las pruebas no se activa.
if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry()
        .UseAzureMonitor()
        .WithTracing(t => t.AddNpgsql().AddProcessor(new TelemetryNoiseFilter()));
    // La sonda /health corre cada pocos segundos y el tiempo real de portería deja peticiones abiertas: no se registran.
    builder.Services.Configure<AspNetCoreTraceInstrumentationOptions>(o =>
        o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health") && !ctx.Request.Path.StartsWithSegments(GateHub.Path));
}

// 2–6. Casos de uso (MediatR, FluentValidation) y persistencia (EF Core, Identity, servicios)
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOnlinePayments(builder.Configuration, builder.Environment);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// 7–8. JWT y políticas por rol
var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = TokenService.SigningKey(jwt),
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = "name",
        };
    });
builder.Services.AddAuthorization(Policies.Add);

// Límite de intentos en ingreso y recuperación: 10 por minuto por IP (configurable).
var authPerMinute = builder.Configuration.GetValue("RateLimit:AuthPerMinute", 10);
var gatewayPerMinute = builder.Configuration.GetValue("RateLimit:GatewayPerMinute", 300);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "anon",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authPerMinute, Window = TimeSpan.FromMinutes(1) }));
    // Webhook de la pasarela: el proveedor avisa desde pocas IP, así que el límite es más alto (*Supuesto*).
    o.AddPolicy(PaymentGatewayController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "anon",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = gatewayPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

// Detrás de un proxy (Azure Container Apps y el reenvío de Next.js) la IP del cliente llega en
// X-Forwarded-For. Sin esto el límite de intentos contaría a todos como una sola IP.
// Solo se activa por configuración, porque la API debe ser accesible solo desde esos proxies.
var forwarded = builder.Configuration.GetValue("ForwardedHeaders:Enabled", false);
if (forwarded)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        // Dos saltos: el ingreso de Container Apps y el proxy de Next.js.
        o.ForwardLimit = builder.Configuration.GetValue("ForwardedHeaders:ForwardLimit", 2);
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

// 9. Tareas programadas (Hangfire sobre PostgreSQL)
var hangfire = builder.Configuration.GetValue("Hangfire:Enabled", true);
if (hangfire)
{
    builder.Services.AddHangfire(c => c.UsePostgreSqlStorage(o =>
        o.UseNpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection"))));
    builder.Services.AddHangfireServer();
    // Correo y push: salen al publicar y se reintentan cada minuto.
    builder.Services.AddScoped<Rexi.Application.Notifications.IDeliveryTrigger, Rexi.Infrastructure.Notifications.HangfireDeliveryTrigger>();
}

// 9b. Tiempo real de portería
builder.Services.AddSignalR();
builder.Services.AddSingleton<Rexi.Application.Gate.IGateAlertSignal, SignalRGateAlertSignal>();

// 10. OpenAPI + Scalar
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase)));
builder.Services.AddOpenApi();

// 11. CORS: solo el frontend, con credenciales (cookie de refresco)
var frontend = builder.Configuration["App:FrontendUrl"] ?? "http://localhost:3000";
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(frontend).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

// 12. Errores como ProblemDetails
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandler>();
builder.Services.AddHealthChecks().AddDbContextCheck<RexiDbContext>("db");

var app = builder.Build();

if (builder.Configuration.GetValue("Database:MigrateOnStartup", true))
    await DevSeeder.MigrateAndSeedAsync(app.Services, app.Environment.IsDevelopment());

if (forwarded) app.UseForwardedHeaders();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/scalar");
    if (hangfire) app.UseHangfireDashboard(builder.Configuration["Hangfire:Dashboard"] ?? "/jobs");
}
else
{
    app.UseHsts();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
// Solo «long polling»: pasa por el reenvío de Next.js y lleva el token en la cabecera. WebSockets y SSE lo pondrían en la dirección, que queda en los registros.
app.MapHub<GateHub>(GateHub.Path, o => o.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling);
app.MapHealthChecks("/health");

if (hangfire)
    app.Services.GetRequiredService<IRecurringJobManager>().AddOrUpdate<Rexi.Infrastructure.Notifications.NotificationDeliveryJob>(
        Rexi.Infrastructure.Notifications.NotificationDeliveryJob.Id, j => j.RunAsync(CancellationToken.None), Cron.Minutely());

app.Run();

/// <summary>Visible para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program;
