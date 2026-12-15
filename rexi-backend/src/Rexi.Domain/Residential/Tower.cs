using Rexi.Domain.Common;

namespace Rexi.Domain.Residential;

public sealed class Tower : BaseEntity
{
    public Guid ComplexId { get; init; }
    /// <summary>Nombre único dentro del conjunto, por ejemplo «Torre A».</summary>
    public required string Name { get; set; }
    public int Floors { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
