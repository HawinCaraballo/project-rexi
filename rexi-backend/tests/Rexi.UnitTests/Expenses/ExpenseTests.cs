using Rexi.Domain.Expenses;

namespace Rexi.UnitTests.Expenses;

public class ExpenseTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));

    private static Expense New(decimal amount = 2_500_000) => new()
    {
        ComplexId = Guid.NewGuid(), CategoryId = Guid.NewGuid(), Description = "Aseo de marzo", Supplier = "Aseo Total",
        ExpenseDate = new DateOnly(2027, 2, 28), Amount = amount,
    };

    [Fact]
    public void Un_gasto_nuevo_queda_activo_y_deja_su_primer_evento()
    {
        var x = New();
        Assert.Equal(ExpenseStatus.Active, x.Status);
        Assert.Equal(ExpenseEventKind.Created, x.Created("Carolina", Now).Kind);
    }

    [Fact]
    public void Corregir_deja_en_el_historial_que_cambio_y_quien()
    {
        var x = New();
        var e = x.Edit(x.CategoryId, x.Description, x.Supplier, x.ExpenseDate, 3_000_000, null, "Carolina", Now);
        Assert.NotNull(e);
        Assert.Equal(ExpenseEventKind.Edited, e.Kind);
        Assert.Equal("Carolina", e.By);
        Assert.Equal("valor", e.Detail);
        Assert.Equal(3_000_000, x.Amount);
    }

    [Fact]
    public void Corregir_sin_cambios_no_deja_evento()
    {
        var x = New();
        Assert.Null(x.Edit(x.CategoryId, x.Description, x.Supplier, x.ExpenseDate, x.Amount, null, "Carolina", Now));
    }

    [Fact]
    public void Anular_pide_motivo_y_deja_el_gasto_en_el_historial()
    {
        var x = New();
        Assert.Null(x.Void("  ", "Carolina", Now));
        var e = x.Void("Factura duplicada", "Carolina", Now);
        Assert.NotNull(e);
        Assert.Equal(ExpenseStatus.Voided, x.Status);
        Assert.Equal("Factura duplicada", x.VoidReason);
        Assert.Equal(ExpenseEventKind.Voided, e.Kind);
    }

    [Fact]
    public void Un_gasto_anulado_no_se_edita_ni_se_anula_otra_vez()
    {
        var x = New();
        x.Void("Duplicado", "Carolina", Now);
        Assert.Null(x.Edit(x.CategoryId, "Otro", x.Supplier, x.ExpenseDate, x.Amount, null, "Carolina", Now));
        Assert.Null(x.Void("Otra vez", "Carolina", Now));
    }
}
