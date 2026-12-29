using Rexi.Domain.Maintenance;

namespace Rexi.UnitTests.Maintenance;

public class TicketTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));

    private static Ticket Fresh() => new() { ComplexId = Guid.NewGuid(), Number = 7, Area = "Ascensor torre A", Description = "Hace ruido al subir", RequestedByName = "Ana" };

    private static Ticket Resolved()
    {
        var t = Fresh();
        t.Assign(Guid.NewGuid(), "Ascensores del Norte", null, "Admin", Now);
        t.Start(null, "Admin", Now);
        t.Resolve("Se cambió el rodamiento", "Admin", Now);
        return t;
    }

    [Fact]
    public void El_consecutivo_se_muestra_con_cuatro_digitos()
    {
        Assert.Equal("MT-0007", Fresh().Code);
        Assert.Equal(TicketStatus.New, Fresh().Status);
    }

    [Fact]
    public void El_camino_completo_deja_cada_paso_en_la_bitacora()
    {
        var t = Resolved();
        Assert.Equal(TicketStatus.Resolved, t.Status);
        Assert.NotNull(t.ResolvedAt);
        Assert.NotNull(t.Close(null, "Admin", Now));
        Assert.Equal(TicketStatus.Closed, t.Status);
    }

    [Fact]
    public void Un_ticket_nuevo_no_se_cierra_ni_se_resuelve_sin_pasar_por_los_pasos()
    {
        var t = Fresh();
        Assert.Null(t.Close(null, "Admin", Now));
        Assert.Null(t.Resolve(null, "Admin", Now));
        Assert.Null(t.Start(null, "Admin", Now));
        Assert.Equal(TicketStatus.New, t.Status);
        Assert.Contains("asigna", Ticket.NextStep(TicketStatus.New));
    }

    [Fact]
    public void Se_puede_reasignar_hasta_ponerlo_en_curso()
    {
        var t = Fresh();
        Assert.NotNull(t.Assign(Guid.NewGuid(), "A", null, "Admin", Now));
        Assert.NotNull(t.Assign(Guid.NewGuid(), "B", "Urgente", "Admin", Now));
        t.Start(null, "Admin", Now);
        Assert.Null(t.Assign(Guid.NewGuid(), "C", null, "Admin", Now));
    }

    [Fact]
    public void El_residente_reabre_una_sola_vez()
    {
        var t = Resolved();
        Assert.NotNull(t.Reopen("Ana", Now));
        Assert.Equal(TicketStatus.Assigned, t.Status);
        Assert.Null(t.ResolvedAt);
        t.Start(null, "Admin", Now);
        t.Resolve(null, "Admin", Now);
        Assert.Null(t.Reopen("Ana", Now));
        Assert.Equal(TicketStatus.Resolved, t.Status);
    }

    [Fact]
    public void Las_notas_no_se_agregan_a_un_ticket_cerrado_ni_vacias()
    {
        var t = Resolved();
        Assert.Null(t.AddNote(" ", "Admin", Now));
        Assert.NotNull(t.AddNote("Llega el técnico el lunes", "Admin", Now));
        t.Close(null, "Admin", Now);
        Assert.Null(t.AddNote("Tarde", "Admin", Now));
    }

    // ───────────── Deshacer ─────────────

    [Fact]
    public void Deshacer_vuelve_un_paso_atras_y_no_dos()
    {
        var t = Fresh();
        t.Events.Add(t.Assign(Guid.NewGuid(), "Ascensores del Norte", null, "Admin", Now)!);
        t.Events.Add(t.Start(null, "Admin", Now.AddSeconds(1))!);
        t.Events.Add(t.Resolve("Listo", "Admin", Now.AddSeconds(2))!);
        t.Events.Add(t.Undo("Admin", Now.AddSeconds(3))!);
        Assert.Equal(TicketStatus.InProgress, t.Status);
        Assert.Null(t.ResolvedAt);
        Assert.Null(t.Undo("Admin", Now.AddSeconds(4)));
        // Después de deshacer sigue el flujo, y lo nuevo también se puede deshacer.
        t.Events.Add(t.Resolve("Ahora sí", "Admin", Now.AddSeconds(5))!);
        Assert.NotNull(t.Undo("Admin", Now.AddSeconds(6)));
        Assert.Equal(TicketStatus.InProgress, t.Status);
    }

    [Fact]
    public void Deshacer_la_primera_asignacion_quita_el_proveedor_y_reasignar_no_se_deshace()
    {
        var t = Fresh();
        t.Events.Add(t.Assign(Guid.NewGuid(), "Uno", null, "Admin", Now)!);
        Assert.NotNull(t.Undo("Admin", Now.AddSeconds(5)));
        Assert.Equal(TicketStatus.New, t.Status);
        Assert.Null(t.ProviderId);

        var other = Fresh();
        other.Events.Add(other.Assign(Guid.NewGuid(), "Uno", null, "Admin", Now)!);
        other.Events.Add(other.Assign(Guid.NewGuid(), "Dos", null, "Admin", Now.AddSeconds(1))!);
        Assert.Null(other.Undo("Admin", Now.AddSeconds(2)));
        Assert.NotNull(other.ProviderId);
    }

    [Fact]
    public void Un_ticket_no_se_deshace_tarde_ni_despues_de_una_nota()
    {
        var t = Fresh();
        t.Events.Add(t.Assign(Guid.NewGuid(), "Uno", null, "Admin", Now)!);
        Assert.Null(t.Undo("Admin", Now.AddSeconds(61)));
        t.Events.Add(t.AddNote("Llamé", "Admin", Now.AddSeconds(5))!);
        Assert.Null(t.Undo("Admin", Now.AddSeconds(6)));
        Assert.Equal(TicketStatus.Assigned, t.Status);
    }
}

public class PreventiveTaskTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));
    private static readonly DateOnly Today = new(2027, 3, 1);

    private static PreventiveTask Task(int every, PeriodUnit unit, DateOnly next) =>
        new() { ComplexId = Guid.NewGuid(), Area = "Cuarto de bombas", Description = "Revisión de bombas", Every = every, Unit = unit, NextDate = next };

    [Theory]
    [InlineData(15, PeriodUnit.Days, "2027-03-16")]
    [InlineData(3, PeriodUnit.Months, "2027-06-01")]
    [InlineData(1, PeriodUnit.Years, "2028-03-01")]
    public void La_siguiente_fecha_suma_la_periodicidad(int every, PeriodUnit unit, string expected)
    {
        var t = Task(every, unit, Today);
        t.Advance(Today);
        Assert.Equal(DateOnly.Parse(expected), t.NextDate);
    }

    [Fact]
    public void Si_el_proceso_estuvo_apagado_la_siguiente_fecha_no_queda_en_el_pasado()
    {
        var t = Task(1, PeriodUnit.Days, Today.AddDays(-10));
        t.Advance(Today);
        Assert.Equal(Today.AddDays(1), t.NextDate);
    }

    [Fact]
    public void Pausada_no_corre_y_al_reanudar_salta_a_una_fecha_que_no_sea_pasada()
    {
        var t = Task(7, PeriodUnit.Days, Today.AddDays(-20));
        Assert.True(t.Runs);
        Assert.True(t.Pause(Now));
        Assert.False(t.Runs);
        Assert.False(t.Pause(Now));
        Assert.True(t.Resume(Today, Now));
        Assert.True(t.NextDate >= Today);
        Assert.True(t.Runs);
    }

    [Fact]
    public void Retirada_no_se_pausa_ni_se_reanuda()
    {
        var t = Task(1, PeriodUnit.Months, Today);
        Assert.True(t.Retire(Now));
        Assert.False(t.Runs);
        Assert.False(t.Pause(Now));
        Assert.False(t.Resume(Today, Now));
        Assert.False(t.Retire(Now));
    }
}
