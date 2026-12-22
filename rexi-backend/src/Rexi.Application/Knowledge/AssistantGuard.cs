using System.Text.RegularExpressions;

namespace Rexi.Application.Knowledge;

/// <summary>
/// Primera barrera de privacidad del bot, antes de llamar a la IA: pregunta por los datos de otra unidad («¿Cuánto debe el apartamento 2-504?»).
/// Lo que no se reconoce aquí lo rechaza el modelo, que además nunca recibe datos de residentes.
/// </summary>
public static partial class AssistantGuard
{
    private const string Unit = @"(?:apartamentos?|aptos?\.?|apts?\.?|casas?|unidad(?:es)?|interior|local|dep[óo]sito|parqueadero)\s*(?:n[úu]mero|no\.?|n[°º]|#)?\s*(?:[a-z]\s*-?\s*)?\d{1,4}(?:\s*-\s*\d{1,4})?\b|\b\d{1,2}\s*-\s*\d{3,4}\b";
    private const string Personal = @"\b(?:deben?|deuda|adeudan?|saldo|moros[oa]s?|en mora|cu[áa]nto pag[aó]|paga|pag[óo]|vive[ns]?|due[ñn][oa]s?|propietari[oa]s?|arrendatari[oa]s?|inquilin[oa]s?|tel[ée]fono|celular|correo|c[ée]dula|placa|se llama|nombre|multas?|visitas?)\b";

    [GeneratedRegex(Unit, RegexOptions.IgnoreCase)]
    private static partial Regex UnitPattern();

    [GeneratedRegex(Personal, RegexOptions.IgnoreCase)]
    private static partial Regex PersonalPattern();

    [GeneratedRegex(@"[\w.+-]+@[\w-]+\.[\w.-]+")]
    private static partial Regex Email();

    [GeneratedRegex(@"\+?\d(?:[\s.\-]?\d){6,}")]
    private static partial Regex LongNumber();

    [GeneratedRegex(@"\b[A-Za-z]{3}\s?-?\d{2}[\dA-Za-z]\b")]
    private static partial Regex Plate();

    public static bool AsksAboutOthers(string question) => UnitPattern().IsMatch(question) && PersonalPattern().IsMatch(question);

    /// <summary>Oculta lo que identificaría a alguien (correo, teléfono, cédula, placa, unidad) antes de mostrar la pregunta a la administración.</summary>
    public static string Redact(string question)
    {
        const string hidden = "[dato oculto]";
        var t = Email().Replace(question, hidden);
        t = LongNumber().Replace(t, hidden);
        t = UnitPattern().Replace(t, hidden);
        return Plate().Replace(t, hidden);
    }
}
