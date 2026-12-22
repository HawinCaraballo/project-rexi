using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;
using Rexi.Infrastructure.Finance;

namespace Rexi.UnitTests.Finance;

/// <summary>Pago en línea (openspec/changes/pago-en-linea-pse): firma, estados de la intención y encendido por configuración.</summary>
public class OnlinePaymentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);
    private static readonly GatewayTransaction Approved = new("RX-1", GatewayStatus.Approved, 400_000, "tx-1");

    private static FakePaymentGateway Gateway(string secret = "secreto-de-prueba") => new(secret, "http://localhost:5080/");
    private static PaymentIntent Intent() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Ana", 400_000, "fake", "RX-1", Now);

    [Fact]
    public void La_notificacion_con_firma_valida_se_lee()
    {
        var g = Gateway();
        var (body, signature) = g.Notify(Approved);
        Assert.Equal(Approved, g.ReadNotification(body, signature));
    }

    [Fact]
    public void Sin_firma_con_otra_llave_o_con_el_contenido_cambiado_no_se_lee()
    {
        var g = Gateway();
        var (body, signature) = g.Notify(Approved);
        Assert.Null(g.ReadNotification(body, null));
        Assert.Null(g.ReadNotification(body, ""));
        Assert.Null(g.ReadNotification(body, "abc"));
        Assert.Null(g.ReadNotification(body.Replace("400000", "900000"), signature));
        Assert.Null(g.ReadNotification(body, Gateway("otra-llave").Notify(Approved).Signature));
    }

    [Fact]
    public void La_intencion_aprobada_no_se_aprueba_dos_veces_ni_se_devuelve()
    {
        var i = Intent();
        var payment = Guid.NewGuid();
        Assert.True(i.Approve(payment, "tx-1", Now));
        Assert.False(i.Approve(Guid.NewGuid(), "tx-2", Now));
        Assert.False(i.Fail("tx-3", Now));
        Assert.Equal((PaymentIntentStatus.Approved, payment, "tx-1", null), (i.Status, i.PaymentId, i.TransactionId, i.NextCheckAt));
    }

    [Fact]
    public void Una_fallida_se_puede_aprobar_si_el_proveedor_confirma_tarde()
    {
        var i = Intent();
        Assert.Equal(Now.AddMinutes(30), i.NextCheckAt);
        Assert.True(i.Fail(null, Now));
        Assert.Null(i.NextCheckAt);
        Assert.True(i.Approve(Guid.NewGuid(), "tx-1", Now));
        Assert.Equal(PaymentIntentStatus.Approved, i.Status);
    }

    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static IServiceCollection Services(string? provider, string environment) => new ServiceCollection().AddOnlinePayments(
        new ConfigurationBuilder().AddInMemoryCollection([new("Payments:Provider", provider)]).Build(), new Env(environment));

    [Fact]
    public void Viene_apagado_y_la_pasarela_de_prueba_no_arranca_fuera_de_desarrollo()
    {
        Assert.DoesNotContain(Services(null, "Production"), s => s.ServiceType == typeof(IPaymentGateway));
        Assert.DoesNotContain(Services("", "Development"), s => s.ServiceType == typeof(IPaymentGateway));
        Assert.Contains(Services("fake", "Development"), s => s.ServiceType == typeof(IPaymentGateway));
        Assert.Throws<InvalidOperationException>(() => Services("fake", "Production"));
        Assert.Throws<InvalidOperationException>(() => Services("fake", "Staging"));
        Assert.Throws<InvalidOperationException>(() => Services("wompi", "Development"));
    }
}
