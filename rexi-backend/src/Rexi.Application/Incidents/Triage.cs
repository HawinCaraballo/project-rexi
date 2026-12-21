using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Rexi.Domain.Incidents;

namespace Rexi.Application.Incidents;

/// <summary>Quita lo que no debe salir a un tercero: correos, teléfonos y documentos. *Supuesto:* basta con detectar números largos y correos.</summary>
public static partial class PersonalDataFilter
{
    public const string Mask = "[dato omitido]";

    public static string Clean(string text) => Digits().Replace(Email().Replace(text, Mask), Mask);

    [GeneratedRegex(@"[\w.+-]+@[\w-]+(\.[\w-]+)+")]
    private static partial Regex Email();

    [GeneratedRegex(@"(?<!\d)(?:\d[\s.-]?){7,}(?!\d)")]
    private static partial Regex Digits();
}

/// <summary>Sin servicio de clasificación: la novedad queda «Sin clasificar» y la administración la clasifica.</summary>
public sealed class NoTriageService : ITriageService
{
    public Task<TriageResult?> ClassifyAsync(string text, string location, CancellationToken ct) => Task.FromResult<TriageResult?>(null);
}

/// <summary>
/// Clasificación por palabras clave: el piso mínimo cuando no hay IA (gas, incendio y humo son siempre urgentes). Si ninguna coincide,
/// no clasifica. *Supuesto:* las palabras y prioridades salen de los ejemplos del cambio; la administración las ajusta al corregir.
/// </summary>
public sealed class KeywordTriageService : ITriageService
{
    private sealed record Rule(IncidentPriority Priority, IncidentCategory Category, string Pattern);

    // De más grave a menos: gana la primera que coincide.
    private static readonly Rule[] Rules =
    [
        new(IncidentPriority.Urgent, IncidentCategory.Security, @"\b(gas|incendio|fuego|humo|explosion|quemando|cortocircuito|chispas|herido|desmayo|infarto|arma|disparo)\b"),
        new(IncidentPriority.Urgent, IncidentCategory.Leak, @"\b(inundacion|inundando)\b"),
        new(IncidentPriority.High, IncidentCategory.Security, @"\b(robo|hurto|ladron|ladrones|asalto|amenaza|pelea|sospechoso|intruso|puerta forzada)\b"),
        new(IncidentPriority.High, IncidentCategory.Leak, @"\b(fuga|fugas|tuberia rota|escape de agua)\b"),
        new(IncidentPriority.High, IncidentCategory.Maintenance, @"\b(ascensor|elevador)\b.*\b(atascado|encerrad[oa]s?|detenido|danado|no funciona)\b|\bsin (agua|luz|energia)\b"),
        new(IncidentPriority.Medium, IncidentCategory.Noise, @"\b(ruido|ruidos|musica|fiesta|gritos|bulla|escandalo)\b"),
        new(IncidentPriority.Medium, IncidentCategory.Leak, @"\b(gotera|goteras|humedad|goteo)\b"),
        new(IncidentPriority.Medium, IncidentCategory.Other, @"\b(plaga|plagas|cucarachas|ratas|ratones|mal olor)\b"),
        new(IncidentPriority.Low, IncidentCategory.Maintenance, @"\b(bombillo|bombillos|lampara|lamparas|luminaria|pintura|jardin|cesped|pasamanos|portero electrico|danado|danada|danados|roto|rota|rotos)\b"),
    ];

    public Task<TriageResult?> ClassifyAsync(string text, string location, CancellationToken ct)
    {
        var normal = Normalize($"{text} {location}");
        foreach (var rule in Rules)
        {
            var m = Regex.Match(normal, rule.Pattern, RegexOptions.CultureInvariant);
            if (m.Success)
                return Task.FromResult<TriageResult?>(new TriageResult(rule.Category, rule.Priority, $"Menciona «{m.Value.Trim()}».", PrioritySource.Rules));
        }
        return Task.FromResult<TriageResult?>(null);
    }

    /// <summary>Minúsculas y sin tildes, para que «inundación» y «inundacion» coincidan.</summary>
    public static string Normalize(string text)
    {
        var d = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
