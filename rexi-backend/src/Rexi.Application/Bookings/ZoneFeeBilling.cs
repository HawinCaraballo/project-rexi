using Rexi.Application.Finance;
using Rexi.Domain.Bookings;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Bookings;

/// <summary>
/// Canon de zonas comunes en la cuota (openspec/changes/canon-zonas-comunes, *Supuesto*): las reservas confirmadas con canon
/// que ya terminaron y ninguna cuota ha tomado entran a la cuota de su unidad como la línea «Zonas comunes».
/// </summary>
public static class ZoneFeeBilling
{
    /// <summary>Una reserva ya ocurrió cuando su hora de fin pasó, en hora de Colombia.</summary>
    public static bool Realized(Booking b, DateTimeOffset now) =>
        b.Date.ToDateTime(TimeOnly.MinValue).AddHours(b.EndHour) <= Colombia.Local(now).DateTime;

    public static async Task<ILookup<Guid, Booking>> ForComplexAsync(IBookingRepository repo, Guid complexId, DateTimeOffset now, CancellationToken ct) =>
        (await repo.UnbilledWithFeeAsync(complexId, ct)).Where(b => Realized(b, now)).OrderBy(b => b.Date).ThenBy(b => b.Hour).ToLookup(b => b.UnitId);

    /// <summary>Anular el borrador: las reservas que tenía quedan libres para la cuota que se regenere.</summary>
    public static async Task ReleaseAsync(IBookingRepository repo, IEnumerable<Guid> feeIds, CancellationToken ct)
    {
        foreach (var b in await repo.OfFeesAsync(feeIds, ct)) b.FeeId = null;
    }

    public static async Task<IReadOnlyDictionary<Guid, IReadOnlyList<ZoneFeeItemDto>>> ItemsForFeesAsync(IBookingRepository repo, IEnumerable<Guid> feeIds, CancellationToken ct) =>
        (await repo.FeeLinesAsync(feeIds, ct)).GroupBy(l => l.FeeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ZoneFeeItemDto>)g.OrderBy(l => l.Date).Select(l => new ZoneFeeItemDto(l.Zone, l.Date, l.Amount)).ToList());

    public static async Task<AccountDto> AttachAsync(IBookingRepository repo, AccountDto account, CancellationToken ct)
    {
        var withFee = account.Fees.Where(f => f.ZoneFee > 0).Select(f => f.Id).ToList();
        if (withFee.Count == 0) return account;
        var items = await ItemsForFeesAsync(repo, withFee, ct);
        return account with { Fees = account.Fees.Select(f => items.TryGetValue(f.Id, out var i) ? f with { ZoneFeeItems = i } : f).ToList() };
    }
}
