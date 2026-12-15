using Rexi.Domain.Common;

namespace Rexi.Domain.Residential;

/// <summary>
/// Núcleo familiar (E06 › CU-1.06.07): quien vive en la unidad sin cuenta. Portería lo encuentra por su documento.
/// Quitar es una baja lógica que se puede deshacer.
/// </summary>
public sealed class HouseholdMember : AuditableEntity
{
    public Guid ComplexId { get; set; }
    public Guid UnitId { get; set; }
    public string FullName { get; set; } = "";
    /// <summary>Con el tipo, como «TI 1234567890».</summary>
    public string Document { get; set; } = "";
    /// <summary>Cuenta del residente que lo agregó: si se cierra su acceso, se cancela con él (CU-1.06.10).</summary>
    public Guid AddedByUserId { get; set; }
    /// <summary>Cuándo confirmó «Me autorizó, o soy su representante legal».</summary>
    public DateTimeOffset ConsentAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
}
