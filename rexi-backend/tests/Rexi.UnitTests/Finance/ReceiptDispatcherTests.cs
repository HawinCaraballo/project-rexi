using Rexi.Application.Finance;
using Rexi.Infrastructure.Finance;

namespace Rexi.UnitTests.Finance;

public class ReceiptDispatcherTests
{
    private static readonly Guid Conjunto = Guid.NewGuid();
    private static IReadOnlyList<Guid> Cuotas(int n) => Enumerable.Range(0, n).Select(_ => Guid.NewGuid()).ToList();

    [Fact]
    public void Repetir_el_envio_en_curso_no_crea_otro()
    {
        var d = new ReceiptDispatcher();
        var primero = d.Start(Conjunto, "2027-01", Cuotas(40));
        var segundo = d.Start(Conjunto, "2027-01", Cuotas(3));

        Assert.Equal(ReceiptDispatchStatus.Sending, primero.Status);
        Assert.Equal(40, segundo.Total);
    }

    [Fact]
    public void Cancelar_detiene_lo_que_falta_y_deja_volver_a_enviar()
    {
        // CU-1.02.05-03: lo que no salió sigue en borrador; un envío nuevo arranca de cero con lo que quedó.
        var d = new ReceiptDispatcher();
        d.Start(Conjunto, "2027-02", Cuotas(40));

        var cancelado = d.Cancel(Conjunto, "2027-02");
        Assert.Equal(ReceiptDispatchStatus.Cancelled, cancelado!.Status);
        Assert.Equal(0, cancelado.Sent);

        var otraVez = d.Start(Conjunto, "2027-02", Cuotas(24));
        Assert.Equal(ReceiptDispatchStatus.Sending, otraVez.Status);
        Assert.Equal(24, otraVez.Total);
    }

    [Fact]
    public void Sin_envio_no_hay_nada_que_cancelar() => Assert.Null(new ReceiptDispatcher().Cancel(Conjunto, "2027-05"));
}
