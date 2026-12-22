using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>
/// API en memoria contra un PostgreSQL de pruebas que se borra y se crea en cada corrida.
/// Conexión: variable REXI_TEST_DB; por defecto, la base local `rexi_test` (ver rexi-backend/README.md).
/// </summary>
public sealed class RexiApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Solo para la base de pruebas, que se destruye al empezar.</summary>
    public const string Password = "clave-de-pruebas-123";

    private static readonly string Connection =
        Environment.GetEnvironmentVariable("REXI_TEST_DB")
        ?? "Host=localhost;Port=5432;Database=rexi_test;Username=rexi_dev;Password=rexi_dev";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", Connection);
        builder.UseSetting("Jwt:Secret", new string('p', 48));
        builder.UseSetting("Seed:DevPassword", Password);
        builder.UseSetting("Storage:Path", Path.Combine(Path.GetTempPath(), "rexi-tests-uploads"));
        builder.UseSetting("Hangfire:Enabled", "false");
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("RateLimit:AuthPerMinute", "1000");
        builder.UseSetting("LateInterest:MaxMonthlyPercent", "2");
        builder.UseSetting("Payments:Provider", "fake");
        builder.UseSetting("RateLimit:GatewayPerMinute", "1000");
        builder.ConfigureTestServices(s =>
        {
            s.AddSingleton<SqlCounter>();
            s.ConfigureDbContext<RexiDbContext>((sp, o) => o.AddInterceptors(sp.GetRequiredService<SqlCounter>()));
        });
    }

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<RexiDbContext>().UseNpgsql(Connection, o => o.UseVector()).UseSnakeCaseNamingConvention().Options;
        await using (var db = new RexiDbContext(options)) await db.Database.EnsureDeletedAsync();
        await DevSeeder.MigrateAndSeedAsync(Services, development: true);
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}

/// <summary>Las clases de prueba comparten una sola API y una sola base, y corren una tras otra.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<RexiApiFactory>
{
    public const string Name = "api";
}

/// <summary>Cuenta las consultas SQL que lee EF, para probar que un reporte no hace más consultas cuando hay más datos.</summary>
public sealed class SqlCounter : DbCommandInterceptor
{
    private int _count;

    public int Count => _count;

    public void Reset() => Interlocked.Exchange(ref _count, 0);

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _count);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
