using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;
using Rexi.Infrastructure.Finance;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Pago en línea con la pasarela de prueba (openspec/changes/pago-en-linea-pse).</summary>
[Collection(ApiCollection.Name)]
public class OnlinePaymentEndpointsTests(RexiApiFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/v1/me/account/online-payments";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).Date);

    private Guid _unit;
    private Guid _complex;
    private Guid _fee;
    private FakePaymentGateway Gateway => factory.Services.GetRequiredService<FakePaymentGateway>();

    private static async Task<HttpClient> As(HttpClient c, string email)
    {
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        return c;
    }

    private async Task Db(Func<RexiDbContext, Task> work)
    {
        using var scope = factory.Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<RexiDbContext>());
    }

    /// <summary>El periodo es el último posible: los pagos cubren primero lo más antiguo, así que esta cuota es la que queda debiendo. Deja la unidad del propietario con $400.000 de saldo, sea cual sea lo que hayan dejado otras pruebas.</summary>
    public async Task InitializeAsync()
    {
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        var account = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        _unit = account.GetProperty("unitId").GetGuid();
        var due = account.GetProperty("balanceDue").GetDecimal();
        var credit = account.GetProperty("creditBalance").GetDecimal();
        await Db(async db =>
        {
            _complex = (await db.Units.AsNoTracking().FirstAsync(u => u.Id == _unit)).ComplexId;
            if (due > 0)
                db.Payments.Add(new Payment { ComplexId = _complex, UnitId = _unit, Amount = due, PaidOn = Today, Status = PaymentStatus.Applied, Origin = PaymentOrigin.Direct, ReportedByName = "previo-en-linea", CreatedAt = DateTimeOffset.UtcNow });
            var fee = new Fee { ComplexId = _complex, UnitId = _unit, Period = "2099-12", DueDate = Today.AddDays(10), BaseAmount = 400_000 + credit, CalculatedTotal = 400_000 + credit, Total = 400_000 + credit, Status = FeeStatus.Sent, SentAt = DateTimeOffset.UtcNow };
            db.Fees.Add(fee);
            await db.SaveChangesAsync();
            _fee = fee.Id;
        });
    }

    public Task DisposeAsync() => Db(async db =>
    {
        await db.PaymentIntents.Where(i => i.UnitId == _unit).ExecuteDeleteAsync();
        await db.Payments.Where(p => p.UnitId == _unit && (p.Origin == PaymentOrigin.Gateway || p.ReportedByName == "previo-en-linea")).ExecuteDeleteAsync();
        await db.Fees.Where(f => f.Id == _fee).ExecuteDeleteAsync();
    });

    private static async Task<JsonElement> Start(HttpClient c)
    {
        var res = await c.PostAsJsonAsync(Url, new { language = "es" });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.EndsWith($"{Url}/{body.GetProperty("reference").GetString()}", res.Headers.Location!.ToString());
        return body;
    }

    private async Task<HttpResponseMessage> Notify(GatewayTransaction t, string? signature = null)
    {
        var (body, good) = Gateway.Notify(t);
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/gateway/fake") { Content = new StringContent(body) };
        req.Headers.Add("X-Signature", signature ?? good);
        return await factory.CreateClient().SendAsync(req);
    }

    private static async Task<decimal> Balance(HttpClient c) => (await c.GetFromJsonAsync<JsonElement>("/api/v1/me/account")).GetProperty("balanceDue").GetDecimal();
    private static async Task<string?> Status(HttpClient c, string reference) => (await c.GetFromJsonAsync<JsonElement>($"{Url}/{reference}")).GetProperty("status").GetString();

    [Fact]
    public async Task Iniciar_pago_crea_la_intencion_por_el_saldo_y_repetir_no_crea_otra()
    {
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        Assert.True((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account")).GetProperty("onlinePayment").GetBoolean());

        var first = await Start(owner);
        Assert.Equal(400_000, first.GetProperty("amount").GetDecimal());
        Assert.Equal("pending", first.GetProperty("status").GetString());
        Assert.StartsWith("http", first.GetProperty("checkoutUrl").GetString());
        var reference = first.GetProperty("reference").GetString()!;
        Assert.Equal(reference, (await Start(owner)).GetProperty("reference").GetString());

        // El saldo no baja hasta que el proveedor confirme, y nadie más ve ese pago.
        Assert.Equal(400_000, await Balance(owner));
        var tenant = await As(factory.CreateClient(), "arrendatario@ejemplo.test");
        Assert.Equal(HttpStatusCode.NotFound, (await tenant.GetAsync($"{Url}/{reference}")).StatusCode);
        var admin = await As(factory.CreateClient(), "admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync(Url, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync(Url, new { })).StatusCode);
    }

    [Fact]
    public async Task Sin_saldo_no_crea_la_intencion()
    {
        await Db(db => db.Fees.Where(f => f.Id == _fee).ExecuteDeleteAsync());
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        var res = await owner.PostAsJsonAsync(Url, new { });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("Estás al día", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
        await Db(async db => Assert.False(await db.PaymentIntents.AnyAsync(i => i.UnitId == _unit)));
    }

    [Fact]
    public async Task Pago_aprobado_baja_el_saldo_genera_recibo_y_la_notificacion_repetida_no_lo_aplica_dos_veces()
    {
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        var reference = (await Start(owner)).GetProperty("reference").GetString()!;
        var approved = new GatewayTransaction(reference, GatewayStatus.Approved, 400_000, "tx-1");

        // Ocho avisos a la vez y uno después: un solo pago, y todos responden 200.
        var all = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Notify(approved)));
        Assert.All(all, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(HttpStatusCode.OK, (await Notify(approved)).StatusCode);

        Assert.Equal(0, await Balance(owner));
        var result = await owner.GetFromJsonAsync<JsonElement>($"{Url}/{reference}");
        Assert.Equal("approved", result.GetProperty("status").GetString());
        Assert.StartsWith("RC-", result.GetProperty("receiptCode").GetString());

        // La administradora lo ve en el estado de cuenta y descarga su recibo.
        var admin = await As(factory.CreateClient(), "admin@ejemplo.test");
        var url = $"/api/v1/complexes/{_complex}/accounts/{_unit}";
        var row = Assert.Single((await admin.GetFromJsonAsync<JsonElement>(url)).GetProperty("payments").EnumerateArray(), p => p.GetProperty("reference").GetString() == reference);
        Assert.Equal("gateway", row.GetProperty("origin").GetString());
        Assert.Equal("applied", row.GetProperty("status").GetString());
        Assert.Equal("2099-12", Assert.Single(row.GetProperty("periods").EnumerateArray()).GetString());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{url}/payments/{row.GetProperty("id").GetString()}/receipt")).StatusCode);

        // Un rechazo que llega tarde no devuelve lo aprobado.
        await Notify(approved with { Status = GatewayStatus.Rejected });
        Assert.Equal("approved", await Status(owner, reference));
    }

    [Fact]
    public async Task Se_aplica_por_el_valor_confirmado_y_lo_que_sobra_es_saldo_a_favor()
    {
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        var reference = (await Start(owner)).GetProperty("reference").GetString()!;
        await Notify(new GatewayTransaction(reference, GatewayStatus.Approved, 450_000));
        var account = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        Assert.Equal((0m, 50_000m), (account.GetProperty("balanceDue").GetDecimal(), account.GetProperty("creditBalance").GetDecimal()));
    }

    [Fact]
    public async Task Firma_invalida_se_rechaza_y_no_cambia_el_saldo()
    {
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        var reference = (await Start(owner)).GetProperty("reference").GetString()!;
        var approved = new GatewayTransaction(reference, GatewayStatus.Approved, 400_000);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Notify(approved, new string('0', 64))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsync("/api/v1/payments/gateway/fake", new StringContent("{}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClient().PostAsync("/api/v1/payments/gateway/otra", new StringContent("{}"))).StatusCode);
        Assert.Equal(400_000, await Balance(owner));
        Assert.Equal("pending", await Status(owner, reference));
        // Una referencia que no es nuestra, bien firmada, se recibe y no hace nada.
        Assert.Equal(HttpStatusCode.OK, (await Notify(approved with { Reference = "RX-DE-OTRO" })).StatusCode);
    }

    [Fact]
    public async Task Pago_rechazado_queda_fallido_y_se_puede_reintentar()
    {
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        var reference = (await Start(owner)).GetProperty("reference").GetString()!;
        await Notify(new GatewayTransaction(reference, GatewayStatus.Rejected, 400_000));
        Assert.Equal("failed", await Status(owner, reference));
        Assert.Equal(400_000, await Balance(owner));
        Assert.NotEqual(reference, (await Start(owner)).GetProperty("reference").GetString());
    }

    [Theory]
    [InlineData(GatewayStatus.Approved, "approved", 0)]
    [InlineData(GatewayStatus.Rejected, "failed", 400_000)]
    [InlineData(GatewayStatus.Unknown, "failed", 400_000)]
    [InlineData(GatewayStatus.Pending, "pending", 400_000)]
    public async Task Sin_respuesta_se_concilia_a_los_30_minutos(GatewayStatus answer, string status, decimal balance)
    {
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        var reference = (await Start(owner)).GetProperty("reference").GetString()!;
        Gateway.Resolve(new GatewayTransaction(reference, answer, 400_000));

        // Antes de los 30 minutos no se consulta.
        Assert.False(await Reconcile());
        await Db(db => db.PaymentIntents.Where(i => i.Reference == reference).ExecuteUpdateAsync(s => s.SetProperty(i => i.NextCheckAt, DateTimeOffset.UtcNow.AddSeconds(-1))));
        Assert.True(await Reconcile());
        Assert.Equal(status, await Status(owner, reference));
        Assert.Equal(balance, await Balance(owner));
        // Con resultado no se vuelve a consultar; si sigue pendiente, espera otros 30 minutos.
        Assert.False(await Reconcile());
    }

    private async Task<bool> Reconcile()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ReconcileOnlinePaymentCommand());
    }

    [Fact]
    public async Task La_pagina_de_prueba_aprueba_y_devuelve_al_residente_a_la_app()
    {
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        var intent = await (await owner.PostAsJsonAsync(Url, new { language = "en" })).Content.ReadFromJsonAsync<JsonElement>();
        var reference = intent.GetProperty("reference").GetString()!;
        var browser = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var page = new Uri(intent.GetProperty("checkoutUrl").GetString()!).PathAndQuery;
        Assert.Contains(reference, await browser.GetStringAsync(page));
        var back = await browser.PostAsync("/api/v1/payments/gateway/fake/checkout", new FormUrlEncodedContent([new("reference", reference), new("status", "Approved")]));
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        Assert.EndsWith($"/en/residente/mi-cuenta/pago?ref={reference}", back.Headers.Location!.ToString());
        Assert.Equal("approved", await Status(owner, reference));
    }

    [Fact]
    public async Task Apagado_no_se_ofrece_ni_se_inicia_ni_se_recibe()
    {
        await using var off = factory.WithWebHostBuilder(b => b.UseSetting("Payments:Provider", ""));
        var owner = await As(off.CreateClient(), "propietario@ejemplo.test");
        Assert.False((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account")).GetProperty("onlinePayment").GetBoolean());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await owner.PostAsJsonAsync(Url, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await off.CreateClient().PostAsync("/api/v1/payments/gateway/fake", new StringContent("{}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await off.CreateClient().GetAsync("/api/v1/payments/gateway/fake/checkout?reference=x")).StatusCode);
    }
}
