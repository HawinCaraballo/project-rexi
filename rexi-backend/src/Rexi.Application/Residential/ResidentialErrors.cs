using System.Globalization;
using Rexi.Application.Common;

namespace Rexi.Application.Residential;

/// <summary>Mensajes de E01, tal cual los textos del prototipo (rexi-frontend › administradora/estructura y conjuntos).</summary>
public static class ResidentialErrors
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-CO");

    public static readonly Error ComplexNotFound = new(ErrorKind.NotFound, "No encontramos ese conjunto.");
    public static readonly Error UnitNotFound = new(ErrorKind.NotFound, "No encontramos esa unidad.");

    public const string UnbalancedCode = "coeficientes-descuadrados";

    /// <summary>409 que la pantalla muestra como aviso, con «Guardar de todos modos» (H10).</summary>
    public static Error Unbalanced(decimal sum) => new(
        ErrorKind.Conflict,
        $"Con este cambio los coeficientes sumarían {Percent(sum)}. Puedes guardar, pero no generar cuotas hasta que sumen 100 %.",
        Extensions: new Dictionary<string, object?> { ["code"] = UnbalancedCode, ["coefficientSum"] = sum });

    public static string Percent(decimal value) => value.ToString("0.####", Es) + " %";
}
