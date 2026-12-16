using Rexi.Domain.Visitors;

namespace Rexi.Application.Visitors;

public interface IVisitRepository
{
    Task<IReadOnlyList<Visit>> GetForUnitAsync(Guid unitId, CancellationToken ct);
    Task<Visit?> GetAsync(Guid id, CancellationToken ct);
    Task<bool> ShortCodeExistsAsync(string code, CancellationToken ct);
    /// <summary>Cupos de visitantes ocupados: visitas adentro con vehículo.</summary>
    Task<int> CountParkedAsync(Guid complexId, CancellationToken ct);
    /// <summary>Visitas adentro de todos los conjuntos, para el aviso de vencidas (CU-1.04.10).</summary>
    Task<IReadOnlyList<Visit>> InsideAsync(CancellationToken ct);
    void Add(Visit visit);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>
/// Reglas del conjunto para visitantes (A8, E09): duración máxima, cupos, documento y el bloqueo por mora de la unidad
/// (<c>OverdueToBlock</c> es el umbral, para el texto «Mientras tengas N cuotas vencidas…»).
/// </summary>
public sealed record VisitorRulesDto(
    int MaxHours, int ParkingTotal, int ParkingUsed, bool RequireDocument, bool BlockedByArrears, bool ArrearsSuspended, int OverdueToBlock);

public static class VisitorDefaults
{
    /// <summary>Tope absoluto de una visita; la regla «Duración máxima de una visita» elige entre 4 y 24 horas.</summary>
    public const int MaxHours = 24;
    public static readonly int[] Durations = [1, 2, 4, 8, 12, 24];
}

/// <summary>Filtros de «Mis visitantes» (CU-1.04.07).</summary>
public enum VisitGroup
{
    Upcoming,
    Inside,
    Frequent,
    Expired,
}

public sealed record VisitDto(
    Guid Id, VisitKind Kind, string VisitorName, string? VisitorDocument, string? Plate, string ShortCode, string QrToken,
    DateTimeOffset StartsAt, DateTimeOffset? EndsAt, IReadOnlyList<int> Days, string? From, string? To, DateOnly? EndDate,
    VisitStatus Status, VisitGroup Group, DateTimeOffset? EnteredAt, DateTimeOffset? ExitedAt, DateTimeOffset? ExtendUntil);

public static class VisitMapping
{
    public static VisitGroup GroupAt(Visit v, DateTimeOffset now)
    {
        if (v.IsInside) return VisitGroup.Inside;
        var s = VisitRules.StatusAt(v, now);
        if (s is VisitStatus.Expired or VisitStatus.Cancelled) return VisitGroup.Expired;
        return v.Kind == VisitKind.Frequent ? VisitGroup.Frequent : VisitGroup.Upcoming;
    }

    /// <summary>Tope para extender una puntual: la duración máxima de la regla desde la entrada, o desde el inicio si aún no entra.</summary>
    public static DateTimeOffset? ExtendCap(Visit v, int maxHours) =>
        v.Kind == VisitKind.OneTime ? (v.EnteredAt ?? v.StartsAt).AddHours(maxHours) : null;

    public static VisitDto ToDto(this Visit v, DateTimeOffset now, int maxHours) =>
        new(v.Id, v.Kind, v.VisitorName, v.VisitorDocument, v.Plate, v.ShortCode, v.QrToken, v.StartsAt, v.EndsAt, v.Days,
            v.From?.ToString("HH:mm"), v.To?.ToString("HH:mm"), v.EndDate, VisitRules.StatusAt(v, now), GroupAt(v, now),
            v.EnteredAt, v.ExitedAt, ExtendCap(v, maxHours));
}
