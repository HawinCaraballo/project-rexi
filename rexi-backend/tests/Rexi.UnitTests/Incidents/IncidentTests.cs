using Rexi.Application.Incidents;
using Rexi.Domain.Incidents;

namespace Rexi.UnitTests.Incidents;

public class IncidentTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));
    private static readonly KeywordTriageService Triage = new();

    private static Incident New() => new() { ComplexId = Guid.NewGuid(), Number = 1, Location = "Piso 4", Description = "Algo pasó en el pasillo", ReportedByName = "Ana", CreatedAt = Now, UpdatedAt = Now };

    [Fact]
    public async Task Novedad_con_riesgo_es_urgente_y_de_seguridad()
    {
        var r = await Triage.ClassifyAsync("Huele a gas en el pasillo del piso 4", "Torre A", default);
        Assert.NotNull(r);
        Assert.Equal(IncidentPriority.Urgent, r.Priority);
        Assert.Equal(IncidentCategory.Security, r.Category);
        Assert.Contains("gas", r.Explanation);
    }

    [Fact]
    public async Task Novedad_menor_es_baja_y_de_mantenimiento()
    {
        var r = await Triage.ClassifyAsync("El bombillo del pasillo está dañado", "Piso 2", default);
        Assert.Equal(IncidentPriority.Low, r!.Priority);
        Assert.Equal(IncidentCategory.Maintenance, r.Category);
    }

    [Theory]
    [InlineData("Hay una fuga de agua en el parqueadero del sótano 1", IncidentPriority.High, IncidentCategory.Leak)]
    [InlineData("Mucho ruido y música en el apartamento de arriba", IncidentPriority.Medium, IncidentCategory.Noise)]
    [InlineData("Hay una inundación en el sótano", IncidentPriority.Urgent, IncidentCategory.Leak)]
    [InlineData("Salió humo del cuarto de máquinas", IncidentPriority.Urgent, IncidentCategory.Security)]
    public async Task Las_reglas_ordenan_de_lo_grave_a_lo_leve(string text, IncidentPriority priority, IncidentCategory category)
    {
        var r = await Triage.ClassifyAsync(text, "", default);
        Assert.Equal(priority, r!.Priority);
        Assert.Equal(category, r.Category);
    }

    [Fact]
    public async Task Sin_palabras_conocidas_no_clasifica()
    {
        Assert.Null(await Triage.ClassifyAsync("Quisiera comentar algo sobre el conjunto", "", default));
        Assert.Null(await new NoTriageService().ClassifyAsync("huele a gas", "", default));
    }

    [Fact]
    public void El_filtro_quita_correos_y_numeros_largos()
    {
        var clean = PersonalDataFilter.Clean("Llamen a Pedro al 300 123 4567 o a pedro@correo.test, cédula 1.020.304.050; hay una fuga en el piso 4");
        Assert.DoesNotContain("4567", clean);
        Assert.DoesNotContain("pedro@", clean);
        Assert.DoesNotContain("1.020", clean);
        Assert.Contains("fuga en el piso 4", clean);
    }

    [Fact]
    public void La_prioridad_corregida_guarda_quien_y_la_sugerencia_original()
    {
        var i = New();
        i.ApplySuggestion(IncidentCategory.Noise, IncidentPriority.Medium, "Menciona «ruido».", PrioritySource.Rules);
        var e = i.ChangePriority(IncidentPriority.High, null, "Ana Admin", Now);
        Assert.NotNull(e);
        Assert.Equal("De «Media» a «Alta»", e.Detail);
        Assert.Equal(IncidentPriority.High, i.Priority);
        Assert.Equal(IncidentPriority.Medium, i.SuggestedPriority);
        Assert.Equal(PrioritySource.Person, i.PrioritySource);
        Assert.Equal("Ana Admin", i.PriorityChangedBy);
        Assert.Null(i.ChangePriority(IncidentPriority.Unclassified, null, "x", Now));
    }

    [Fact]
    public void La_bandeja_pone_lo_urgente_primero_y_lo_sin_clasificar_antes_que_lo_leve()
    {
        Assert.True(Incident.Rank(IncidentPriority.Urgent) < Incident.Rank(IncidentPriority.High));
        Assert.True(Incident.Rank(IncidentPriority.High) < Incident.Rank(IncidentPriority.Unclassified));
        Assert.True(Incident.Rank(IncidentPriority.Unclassified) < Incident.Rank(IncidentPriority.Medium));
        Assert.True(Incident.Rank(IncidentPriority.Medium) < Incident.Rank(IncidentPriority.Low));
    }

    [Fact]
    public void Una_novedad_cerrada_no_cambia()
    {
        var i = New();
        Assert.NotNull(i.Review(null, "a", Now));
        Assert.Null(i.Review(null, "a", Now));
        Assert.NotNull(i.Attend("Listo", "a", Now));
        Assert.Null(i.Discard(null, "a", Now));
        Assert.Null(i.AddNote("x", "a", Now));
        Assert.Null(i.ChangePriority(IncidentPriority.Low, null, "a", Now));
    }
}
