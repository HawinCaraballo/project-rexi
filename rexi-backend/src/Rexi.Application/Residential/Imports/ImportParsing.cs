using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Rexi.Application.Residential.Imports;

/// <summary>Columnas de la plantilla (F1, `columnasPlantilla` del prototipo) y cómo se leen sus celdas.</summary>
public static partial class ImportParsing
{
    public const string Tower = "Torre";
    public const string Number = "Número de unidad";
    public const string Floor = "Piso";
    public const string Area = "Área (m²)";
    public const string Coefficient = "Coeficiente";
    public const string ParkingCoefficient = "Coeficiente del parqueadero";
    public const string StorageCoefficient = "Coeficiente del depósito";
    public const string AssignedParking = "Parqueaderos asignados";
    public const string ParkingSlots = "Identificación del parqueadero";
    public const string Storage = "Depósito";

    public const string BudgetSheet = "Conjunto";
    public const string BudgetLabel = "Presupuesto anual aprobado";

    public static readonly string[] Columns =
        [Tower, Number, Floor, Area, Coefficient, ParkingCoefficient, StorageCoefficient, AssignedParking, ParkingSlots, Storage];

    /// <summary>Compara encabezados sin tildes, mayúsculas, espacios dobles ni unidades entre paréntesis («Área (m2)» = «area»).</summary>
    public static string Key(string? header)
    {
        if (string.IsNullOrWhiteSpace(header)) return "";
        var text = Parens().Replace(header, " ").Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in text)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(ch));
        return Spaces().Replace(sb.ToString(), " ").Trim();
    }

    /// <summary>
    /// Coeficiente en decimal (0,028125) o porcentaje (2,8125 % o 2,8125). Devuelve el porcentaje y,
    /// si se leyó de un decimal, el texto original para mostrar «Leído de 0,028125».
    /// </summary>
    public static bool TryCoefficient(string? text, out decimal percent, out string? readFrom)
    {
        percent = 0;
        readFrom = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var raw = text.Trim();
        var isPercent = raw.EndsWith('%');
        if (!TryNumber(raw.TrimEnd('%'), out var value) || value <= 0) return false;
        if (isPercent || value >= 1) percent = value;
        else
        {
            percent = value * 100;
            readFrom = raw;
        }
        percent = decimal.Round(percent, 6);
        return percent <= 100;
    }

    /// <summary>Número con coma o punto decimal (Excel en español escribe 2,8125).</summary>
    public static bool TryNumber(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text.Trim().Replace(" ", "");
        if (t.Contains(',') && t.Contains('.')) t = t.Replace(".", "").Replace(',', '.');
        else t = t.Replace(',', '.');
        return decimal.TryParse(t, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Pesos: «$ 307.200.000», «307200000» o «307.200.000,50».</summary>
    public static bool TryMoney(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text.Replace("$", "").Replace(" ", "").Replace("COP", "", StringComparison.OrdinalIgnoreCase).Trim();
        if (Thousands().IsMatch(t)) t = t.Replace(".", "");
        else if (t.Contains(',') && t.Contains('.')) t = t.Replace(".", "").Replace(',', '.');
        else t = t.Replace(',', '.');
        return decimal.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) && value > 0;
    }

    public static bool TryWhole(string? text, out int value)
    {
        value = 0;
        if (!TryNumber(text, out var d) || d != decimal.Truncate(d) || d < 0 || d > int.MaxValue) return false;
        value = (int)d;
        return true;
    }

    public static List<string> Slots(string? text) =>
        string.IsNullOrWhiteSpace(text) ? [] : text.Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    [GeneratedRegex(@"\([^)]*\)")] private static partial Regex Parens();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")] private static partial Regex Thousands();
}
