namespace Rexi.Domain.Residential;

/// <summary>
/// La suma de coeficientes del conjunto debe dar 100 %. Tolerancia de redondeo de F1 (corrección H10):
/// 99,99 %–100,01 % (*Supuesto*: confirmar con el contador). Fuera de ella se puede guardar, pero no generar cuotas.
/// </summary>
public static class Coefficients
{
    public const decimal Min = 99.99m;
    public const decimal Max = 100.01m;

    public static bool IsBalanced(decimal sum) => sum is >= Min and <= Max;
}

/// <summary>Estado de la estructura en «Mis conjuntos» (CU-1.01.01).</summary>
public enum StructureStatus
{
    /// <summary>«Listo para cobrar».</summary>
    Ready,
    /// <summary>«Sin torres ni unidades».</summary>
    Empty,
    /// <summary>«Coeficientes por cuadrar».</summary>
    Unbalanced,
}
