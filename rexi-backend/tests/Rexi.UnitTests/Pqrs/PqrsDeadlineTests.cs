using Rexi.Domain.Pqrs;
using Rexi.Domain.Visitors;

namespace Rexi.UnitTests.Pqrs;

/// <summary>CU-1.08.05-04 y CU-1.08.06-02: el plazo cuenta días hábiles con festivos de Colombia.</summary>
public sealed class PqrsDeadlineTests
{
    private static DateTimeOffset At(int y, int m, int d, int h = 10) => Colombia.At(new DateOnly(y, m, d), new TimeOnly(h, 0));

    private static PqrsCase Filed(DateTimeOffset at) => new()
    {
        AuthorName = "Laura Méndez Ortiz", Text = "La reja del parque infantil tiene una punta suelta.", CreatedAt = at, DeadlineFrom = at,
        Status = PqrsStatus.Received,
    };

    [Fact]
    public void Festivos_de_fin_de_2026_y_comienzo_de_2027()
    {
        // Los del prototipo: Todos los Santos y la Independencia de Cartagena se trasladan al lunes; Reyes y San José también.
        foreach (var d in new[] { "2026-11-02", "2026-11-16", "2026-12-08", "2026-12-25", "2027-01-01", "2027-01-11", "2027-03-22" })
            Assert.True(ColombiaHolidays.IsHoliday(DateOnly.Parse(d)), d);
        Assert.False(ColombiaHolidays.IsHoliday(new DateOnly(2026, 11, 1)));
        // Semana Santa 2027: jueves 25 y viernes 26 de marzo.
        Assert.True(ColombiaHolidays.IsHoliday(new DateOnly(2027, 3, 25)));
        Assert.True(ColombiaHolidays.IsHoliday(new DateOnly(2027, 3, 26)));
    }

    [Fact]
    public void Radicada_el_viernes_11_de_diciembre_vence_el_5_de_enero()
    {
        var d = PqrsRules.Deadline(Filed(At(2026, 12, 11)), At(2026, 12, 11, 11));
        Assert.Equal(new DateOnly(2027, 1, 5), d.Due);
        Assert.Equal(new DateOnly(2026, 12, 7), PqrsRules.Deadline(Filed(At(2026, 11, 13)), At(2026, 12, 11)).Due);
        Assert.Equal(15, d.Left);
        Assert.Equal(PqrsDeadlineState.OnTime, d.State);
    }

    [Theory]
    [InlineData(2026, 11, 13, PqrsDeadlineState.Overdue, -3)]   // PQRS-2026-028: venció el 7 dic (el 8 es festivo)
    [InlineData(2026, 11, 20, PqrsDeadlineState.DueSoon, 1)]    // PQRS-2026-033: queda 1 día hábil
    [InlineData(2026, 11, 23, PqrsDeadlineState.DueSoon, 2)]    // PQRS-2026-035: quedan 2 días hábiles
    [InlineData(2026, 12, 10, PqrsDeadlineState.OnTime, 14)]    // PQRS-2026-040: quedan 14 días hábiles
    public void El_plazo_de_cada_PQRS_del_prototipo(int y, int m, int d, PqrsDeadlineState state, int left)
    {
        var deadline = PqrsRules.Deadline(Filed(At(y, m, d)), At(2026, 12, 11));
        Assert.Equal(state, deadline.State);
        Assert.Equal(left, deadline.Left);
    }

    [Fact]
    public void La_respondida_se_cierra_sola_5_dias_despues()
    {
        var p = Filed(At(2026, 11, 24));
        p.Status = PqrsStatus.Answered;
        p.AnsweredAt = At(2026, 12, 9, 15);
        Assert.Equal(new DateOnly(2026, 12, 14), PqrsRules.AutoCloseOn(p));
        Assert.Equal("PQRS-2026-042", PqrsRules.Number(2026, 42));
    }
}
