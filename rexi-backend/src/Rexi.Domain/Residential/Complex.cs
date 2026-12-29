using Rexi.Domain.Common;

namespace Rexi.Domain.Residential;

/// <summary>Cómo se calcula la cuota de administración (F1, corrección H09).</summary>
public enum FeeMethod
{
    /// <summary>Presupuesto anual × coeficiente de la unidad ÷ 12.</summary>
    Coefficient,
    /// <summary>El mismo valor mensual para todas las unidades.</summary>
    Fixed,
}

/// <summary>Conjunto residencial (E01 › CU-1.01.02).</summary>
public sealed class Complex : AuditableEntity
{
    public const int DefaultPaymentDeadlineDay = 15;

    public required string Name { get; set; }
    /// <summary>NIT con dígito de verificación, tal como se escribió (900123456-7 o 900.123.456-7).</summary>
    public required string Nit { get; set; }
    public required string Address { get; set; }
    public required string City { get; set; }
    public FeeMethod FeeMethod { get; set; } = FeeMethod.Coefficient;
    /// <summary>Presupuesto anual aprobado por la asamblea. Lo usa la cuota por coeficiente.</summary>
    public decimal? AnnualBudget { get; set; }
    /// <summary>Cuota mensual por unidad. La usa la cuota fija.</summary>
    public decimal? FixedMonthlyFee { get; set; }
    /// <summary>Día del mes en que vence la cuota: del 1 al 28, para que exista en todos los meses.</summary>
    public int PaymentDeadlineDay { get; set; } = DefaultPaymentDeadlineDay;
    public bool IsActive { get; set; } = true;

    /// <summary>Falta el valor que la cuota necesita para calcularse.</summary>
    public bool IsFeeValueMissing => FeeMethod == FeeMethod.Coefficient
        ? AnnualBudget is not > 0
        : FixedMonthlyFee is not > 0;
}

/// <summary>Relación del residente con su unidad (E06). El arrendatario ve y paga; el paz y salvo es del propietario.</summary>
public enum ResidentRelation
{
    Owner,
    Tenant,
}

/// <summary>
/// Quién vive en cada unidad: propietario o arrendatario (E06). *Supuesto:* vínculo mínimo para Mi cuenta (CU-1.02.06);
/// la activación y la invitación del arrendatario (E06) lo amplían.
/// </summary>
public sealed class UnitResident
{
    public Guid ComplexId { get; init; }
    public Guid UnitId { get; init; }
    public Guid UserId { get; init; }
    public ResidentRelation Relation { get; init; }
}

/// <summary>Quién administra cada conjunto. Una administradora puede llevar varios (CU-1.01.01).</summary>
public sealed class ComplexManager
{
    public Guid ComplexId { get; init; }
    public Guid UserId { get; init; }
    /// <summary>Con fecha, ya no administra este conjunto. Las consultas normales no traen estas filas (filtro global).</summary>
    public DateTimeOffset? DeactivatedAt { get; set; }
}
