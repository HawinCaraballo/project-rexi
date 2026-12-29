using Rexi.Domain.Fines;

namespace Rexi.UnitTests.Fines;

public class FineTests
{
    private static readonly DateTimeOffset Monday = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));

    private static Fine Proposed() => new() { Offense = "Ruido", Description = "Música a las 2 a. m.", ProposedBy = Guid.NewGuid(), ProposedByName = "Jorge", CreatedAt = Monday };

    private static Fine Approved(decimal amount = 100_000)
    {
        var f = Proposed();
        Assert.NotNull(f.Approve(amount, "Carolina", Monday));
        return f;
    }

    [Fact]
    public void Una_multa_nueva_queda_por_aprobar_sin_valor()
    {
        var f = Proposed();
        Assert.Equal(FineStatus.PendingApproval, f.Status);
        Assert.Null(f.Amount);
        Assert.Equal(FineEventKind.Proposed, f.Propose(Monday).Kind);
    }

    [Fact]
    public void Aprobar_fija_el_valor_y_la_fecha()
    {
        var f = Approved(150_000);
        Assert.Equal(FineStatus.Approved, f.Status);
        Assert.Equal(150_000, f.Amount);
        Assert.Equal(Monday, f.ApprovedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void No_se_aprueba_sin_un_valor_mayor_que_cero(decimal amount)
    {
        var f = Proposed();
        Assert.Null(f.Approve(amount, "Carolina", Monday));
        Assert.Equal(FineStatus.PendingApproval, f.Status);
    }

    [Fact]
    public void Rechazar_pide_motivo_y_solo_desde_por_aprobar()
    {
        var f = Proposed();
        Assert.Null(f.Reject("  ", "Carolina", Monday));
        Assert.Equal(FineStatus.PendingApproval, f.Status);
        Assert.NotNull(f.Reject("No hay evidencia", "Carolina", Monday));
        Assert.Equal(FineStatus.Rejected, f.Status);
        Assert.Null(f.Approve(1000, "Carolina", Monday));
        Assert.Null(Approved().Reject("Tarde", "Carolina", Monday));
    }

    [Fact]
    public void Decidir_dos_veces_no_cambia_nada()
    {
        var f = Approved();
        Assert.Null(f.Approve(999, "Otra", Monday));
        Assert.Equal(100_000, f.Amount);
    }

    [Fact]
    public void El_plazo_de_apelacion_son_cinco_dias_habiles()
    {
        // Lunes 1 de marzo de 2027 → el último día es el lunes 8.
        Assert.Equal(new DateOnly(2027, 3, 8), FineRules.AppealDeadline(Monday));
    }

    [Fact]
    public void Un_festivo_no_cuenta_como_dia_habil()
    {
        // Aprobada el miércoles 17 de marzo de 2027: San José se traslada al lunes 22 y Jueves y Viernes Santo caen el 25 y el 26.
        // Cuentan jueves 18, viernes 19, martes 23, miércoles 24 y lunes 29: el plazo termina el 29.
        var wednesday = new DateTimeOffset(2027, 3, 17, 9, 0, 0, TimeSpan.FromHours(-5));
        Assert.Equal(new DateOnly(2027, 3, 29), FineRules.AppealDeadline(wednesday));
    }

    [Fact]
    public void Se_apela_una_vez_y_dentro_del_plazo()
    {
        var f = Approved();
        var inTime = Monday.AddDays(7);
        Assert.NotNull(f.Appeal("No fui yo", null, "Laura", inTime));
        Assert.Equal(FineStatus.InAppeal, f.Status);
        Assert.Null(f.Appeal("Otra vez", null, "Laura", inTime));
    }

    [Fact]
    public void No_se_apela_con_el_plazo_vencido()
    {
        var f = Approved();
        Assert.Null(f.Appeal("Tarde", null, "Laura", Monday.AddDays(8)));
        Assert.Equal(FineStatus.Approved, f.Status);
    }

    [Fact]
    public void Solo_se_apela_una_multa_aprobada()
    {
        Assert.Null(Proposed().Appeal("Motivo", null, "Laura", Monday));
    }

    [Fact]
    public void Aceptar_la_apelacion_deja_la_multa_sin_efecto_y_rechazarla_la_deja_firme()
    {
        var a = Approved();
        a.Appeal("Motivo", null, "Laura", Monday);
        Assert.Null(a.ResolveAppeal(true, "", "Carolina", Monday));
        Assert.NotNull(a.ResolveAppeal(true, "Tenía razón", "Carolina", Monday));
        Assert.Equal(FineStatus.Dismissed, a.Status);
        Assert.Null(a.ResolveAppeal(false, "Otra", "Carolina", Monday));

        var b = Approved();
        b.Appeal("Motivo", null, "Laura", Monday);
        Assert.NotNull(b.ResolveAppeal(false, "No procede", "Carolina", Monday));
        Assert.Equal(FineStatus.Final, b.Status);
    }

    [Fact]
    public void Pasa_a_firme_al_vencer_el_plazo_sin_apelacion_y_es_idempotente()
    {
        var f = Approved();
        Assert.Null(f.Firm(Monday.AddDays(3)));
        Assert.NotNull(f.Firm(Monday.AddDays(8)));
        Assert.Equal(FineStatus.Final, f.Status);
        Assert.Null(f.Firm(Monday.AddDays(9)));
    }

    [Fact]
    public void Una_multa_en_apelacion_no_pasa_a_firme_aunque_venza_el_plazo()
    {
        var f = Approved();
        f.Appeal("Motivo", null, "Laura", Monday.AddDays(1));
        Assert.Null(f.Firm(Monday.AddDays(30)));
        Assert.Equal(FineStatus.InAppeal, f.Status);
    }

    [Fact]
    public void Cobrar_y_soltar_solo_aplican_a_una_firme_con_cuota()
    {
        var f = Approved();
        f.Firm(Monday.AddDays(8));
        var fee = Guid.NewGuid();
        Assert.Null(f.Charge(Monday));
        Assert.True(f.Attach(fee));
        Assert.False(f.Attach(Guid.NewGuid()));
        Assert.NotNull(f.Release(Monday));
        Assert.Null(f.FeeId);
        Assert.True(f.Attach(fee));
        Assert.NotNull(f.Charge(Monday));
        Assert.Equal(FineStatus.Charged, f.Status);
        Assert.Null(f.Release(Monday));
    }

    [Fact]
    public void Anular_pide_motivo_y_no_aplica_a_lo_cobrado_ni_a_lo_final()
    {
        var f = Approved();
        Assert.Null(f.Annul("", "Carolina", Monday));
        Assert.NotNull(f.Annul("Error del vigilante", "Carolina", Monday));
        Assert.Equal(FineStatus.Annulled, f.Status);
        Assert.Null(f.Annul("Otra", "Carolina", Monday));

        var charged = Approved();
        charged.Firm(Monday.AddDays(8));
        charged.Attach(Guid.NewGuid());
        charged.Charge(Monday);
        Assert.Null(charged.Annul("Tarde", "Carolina", Monday));
        Assert.Null(Proposed().Annul("Antes", "Carolina", Monday));
    }

    // ───────────── Deshacer ─────────────

    /// <summary>Lo que hace la base: el evento queda en el historial de la multa.</summary>
    private static Fine Decided(Func<Fine, FineEvent?> decide, Fine? fine = null)
    {
        var f = fine ?? Proposed();
        f.Events.Add(decide(f)!);
        return f;
    }

    [Fact]
    public void Deshacer_una_aprobacion_la_deja_por_aprobar_sin_valor()
    {
        var f = Decided(x => x.Approve(100_000, "Carolina", Monday));
        Assert.Equal(FineEventKind.Undone, f.Undo("Carolina", Monday.AddSeconds(20))!.Kind);
        Assert.Equal(FineStatus.PendingApproval, f.Status);
        Assert.Null(f.Amount);
        Assert.Null(f.ApprovedAt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Deshacer_la_resolucion_de_una_apelacion_la_vuelve_a_abrir(bool accept)
    {
        var f = Decided(x => x.Approve(100_000, "Carolina", Monday));
        Decided(x => x.Appeal("No fui yo", null, "Ana", Monday.AddHours(1)), f);
        Decided(x => x.ResolveAppeal(accept, "Se revisó", "Carolina", Monday.AddHours(2)), f);
        Assert.NotNull(f.Undo("Carolina", Monday.AddHours(2).AddSeconds(5)));
        Assert.Equal(FineStatus.InAppeal, f.Status);
        Assert.Null(f.AppealResolution);
    }

    [Fact]
    public void No_se_deshace_tarde_ni_la_decision_de_otra_persona_ni_una_anulacion()
    {
        var f = Decided(x => x.Approve(100_000, "Carolina", Monday));
        Assert.Null(f.Undo("Carolina", Monday.AddSeconds(61)));
        Assert.Null(f.Undo("Otra persona", Monday.AddSeconds(5)));
        Assert.Equal(FineStatus.Approved, f.Status);
        Decided(x => x.Annul("Fue un error", "Carolina", Monday.AddHours(1)), f);
        Assert.Null(f.Undo("Carolina", Monday.AddHours(1)));
        Assert.Equal(FineStatus.Annulled, f.Status);
    }

    [Fact]
    public void Si_el_residente_ya_apelo_la_aprobacion_no_se_deshace()
    {
        var f = Decided(x => x.Approve(100_000, "Carolina", Monday));
        Decided(x => x.Appeal("No fui yo", null, "Ana", Monday.AddSeconds(10)), f);
        Assert.Null(f.Undo("Carolina", Monday.AddSeconds(20)));
        Assert.Equal(FineStatus.InAppeal, f.Status);
    }
}
