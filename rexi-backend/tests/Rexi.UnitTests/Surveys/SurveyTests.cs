using Rexi.Domain.Announcements;
using Rexi.Domain.Surveys;

namespace Rexi.UnitTests.Surveys;

public class SurveyTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));

    private static Survey Open(AudienceKind audience = AudienceKind.Complex, params Guid[] towers) =>
        new() { ComplexId = Guid.NewGuid(), Question = "¿Pintamos la fachada de azul o gris?", Audience = audience, TowerIds = [.. towers], ClosesAt = Now.AddDays(7) };

    [Fact]
    public void Una_encuesta_nueva_esta_abierta_y_acepta_votos_hasta_su_cierre()
    {
        var s = Open();
        Assert.Equal(SurveyStatus.Open, s.Status);
        Assert.True(s.AcceptsVotes(Now));
        Assert.False(s.AcceptsVotes(Now.AddDays(7)));
    }

    [Fact]
    public void Cerrar_deja_de_aceptar_votos_y_solo_cierra_una_vez()
    {
        var s = Open();
        Assert.True(s.Close(Now));
        Assert.Equal(SurveyStatus.Closed, s.Status);
        Assert.False(s.AcceptsVotes(Now));
        Assert.False(s.Close(Now));
    }

    [Fact]
    public void Cancelar_pide_motivo_y_deja_la_encuesta_sin_resultados()
    {
        var s = Open();
        Assert.False(s.Cancel(" ", Now));
        Assert.True(s.Cancel("Se resolvió en la reunión", Now));
        Assert.Equal(SurveyStatus.Cancelled, s.Status);
        Assert.Equal("Se resolvió en la reunión", s.CancelReason);
        Assert.False(s.Close(Now));
        Assert.False(s.Cancel("Otra vez", Now));
    }

    [Fact]
    public void La_audiencia_por_torre_deja_fuera_a_las_demas()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var s = Open(AudienceKind.Towers, a);
        Assert.True(s.Includes(a));
        Assert.False(s.Includes(b));
        Assert.False(s.Includes(null));
        Assert.True(Open().Includes(b));
    }
}
