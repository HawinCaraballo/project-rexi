using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Application.Rules;
using Rexi.Domain.Bookings;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;
using Rexi.Domain.Rules;
using Rexi.Domain.Visitors;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Bookings;

internal static class BookingText
{
    public static DateTimeOffset Now(TimeProvider clock) => Colombia.Local(clock.GetUtcNow());

    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(Now(clock).DateTime);

    public static ZoneDto ToDto(BookingZone z) => new(
        z.Id, z.Name, z.Capacity, z.BlockHours, z.NoticeDays, z.CancelHours, z.MaxPerMonth, z.RequiresApproval,
        z.Schedule.OrderBy(d => (d.Day + 6) % 7).Select(d => new ZoneDayDto(d.Day, d.Opens, d.Closes)).ToList(), z.CanonAmount);

    public static BookingDto ToDto(Booking b, string zone, string unit, DateTimeOffset now) => new(
        b.Id, b.ZoneId, zone, b.UnitId, unit, b.BookedByName, b.Date, b.Hour, b.EndHour, b.People, b.Note, b.Status, b.Reason,
        b.CancelHours, BookingRules.CanCancel(b, now), b.CreatedAt, b.FeeAmount);

    public static async Task<Dictionary<Guid, string>> UnitLabelsAsync(IResidentRepository residents, Guid complexId, CancellationToken ct) =>
        (await residents.UnitsAsync(complexId, ct)).ToDictionary(u => u.Id, u => u.Label);

    /// <summary>Quien vive en la unidad reserva (propietario o arrendatario, F6). El propietario que no vive allí no.</summary>
    public static async Task<Resident?> HomeAsync(IResidentRepository residents, ICurrentUser user, Guid? unitId, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, unitId, ct);
        return me is { LivesInUnit: true } ? me : null;
    }

    /// <summary>
    /// CU-1.07.09 y CU-1.09.06: «Bloquear reservas por mora» desde el umbral de la regla y después del aviso previo;
    /// suspendida con un comprobante en validación.
    /// </summary>
    public static async Task<(bool Blocked, bool Suspended)> ArrearsAsync(IRuleRepository rules, IFinanceRepository finance, Resident me, DateOnly today, CancellationToken ct)
    {
        var state = await ArrearsBlocks.ForUnitAsync(rules, finance, me.ComplexId, me.UnitId, today, ct);
        return (state.BlocksBookings, state.Suspended(RuleCatalog.BlockBookings));
    }

    public static ValidationException Field(string key, string message) => new(new Dictionary<string, string[]> { [key] = [message] });
}

/// <summary>C5: zonas que se reservan y si la mora bloquea reservas nuevas.</summary>
public sealed record GetMyBookingZonesQuery(Guid? UnitId) : IRequest<Result<MyBookingZonesDto>>;

public sealed class GetMyBookingZonesHandler(IBookingRepository repo, IResidentRepository residents, IFinanceRepository finance, IRuleRepository rules, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyBookingZonesQuery, Result<MyBookingZonesDto>>
{
    public async Task<Result<MyBookingZonesDto>> Handle(GetMyBookingZonesQuery r, CancellationToken ct)
    {
        var me = await BookingText.HomeAsync(residents, user, r.UnitId, ct);
        if (me is null) return Result.Failure<MyBookingZonesDto>(BookingErrors.NoHome);
        var (blocked, suspended) = await BookingText.ArrearsAsync(rules, finance, me, BookingText.Today(clock), ct);
        var zones = (await repo.ZonesAsync(me.ComplexId, ct)).OrderBy(z => z.CreatedAt).Select(BookingText.ToDto).ToList();
        return Result.Success(new MyBookingZonesDto(me.UnitId, blocked, suspended, zones));
    }
}

/// <summary>CU-1.07.08: los próximos 14 días de la zona con cada bloque y la regla que incumple cada día para la unidad.</summary>
public sealed record GetZoneAvailabilityQuery(Guid ZoneId, Guid? UnitId) : IRequest<Result<ZoneAvailabilityDto>>;

public sealed class GetZoneAvailabilityHandler(IBookingRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetZoneAvailabilityQuery, Result<ZoneAvailabilityDto>>
{
    public async Task<Result<ZoneAvailabilityDto>> Handle(GetZoneAvailabilityQuery r, CancellationToken ct)
    {
        var me = await BookingText.HomeAsync(residents, user, r.UnitId, ct);
        if (me is null) return Result.Failure<ZoneAvailabilityDto>(BookingErrors.NoHome);
        var zone = await repo.GetZoneAsync(r.ZoneId, ct);
        if (zone is null || zone.ComplexId != me.ComplexId) return Result.Failure<ZoneAvailabilityDto>(BookingErrors.ZoneNotFound);

        var now = BookingText.Now(clock);
        var today = DateOnly.FromDateTime(now.DateTime);
        var last = today.AddDays(BookingDefaults.Days - 1);
        var closures = await repo.ClosuresAsync(me.ComplexId, zone.Id, today, last, ct);
        // El máximo mensual cuenta todo el mes, también los días fuera de la ventana.
        var active = await repo.ActiveAsync(zone.Id, new DateOnly(today.Year, today.Month, 1), new DateOnly(last.Year, last.Month, 1).AddMonths(1).AddDays(-1), ct);
        var mine = active.Where(b => b.UnitId == me.UnitId).ToList();
        var days = Enumerable.Range(0, BookingDefaults.Days).Select(i =>
        {
            var date = today.AddDays(i);
            var blocks = BookingRules.Blocks(zone, date)
                .Select(h => new BlockDto(h, h + zone.BlockHours, BookingRules.StateOf(zone, date, h, now, closures, active))).ToList();
            return new DayAvailabilityDto(date, BookingRules.BrokenRule(zone, date, today, mine), blocks);
        }).ToList();
        return Result.Success(new ZoneAvailabilityDto(zone.Id, days));
    }
}

/// <summary>
/// CU-1.07.08: con aprobación queda pendiente y el bloque apartado; sin aprobación se confirma al instante. Si otra unidad
/// tomó el bloque, gana la primera (índice único en la base). Sin cobro en el MVP 1.
/// </summary>
public sealed record CreateBookingCommand(Guid? UnitId, Guid? ZoneId, DateOnly? Date, int? Hour, int? People, string? Note) : IRequest<Result<BookingDto>>;

public sealed class CreateBookingValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingValidator()
    {
        RuleFor(x => x.ZoneId).NotNull().WithMessage("Elige la zona");
        When(x => x.ZoneId is not null, () =>
        {
            RuleFor(x => x.Date).NotNull().WithMessage("Elige el día y la hora");
            RuleFor(x => x.Hour).NotNull().WithMessage("Elige el día y la hora").When(x => x.Date is not null);
            RuleFor(x => x.People).Must(p => p is > 0).WithMessage("Escribe cuántas personas van");
        });
        RuleFor(x => x.Note).MaximumLength(300).WithMessage("Escribe hasta 300 caracteres");
    }
}

public sealed class CreateBookingHandler(
    IBookingRepository repo, IResidentRepository residents, IFinanceRepository finance, IRuleRepository rules, IBookingNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CreateBookingCommand, Result<BookingDto>>
{
    public async Task<Result<BookingDto>> Handle(CreateBookingCommand r, CancellationToken ct)
    {
        var me = await BookingText.HomeAsync(residents, user, r.UnitId, ct);
        if (me is null) return Result.Failure<BookingDto>(BookingErrors.NoHome);
        var zone = await repo.GetZoneAsync(r.ZoneId!.Value, ct);
        if (zone is null || zone.ComplexId != me.ComplexId) return Result.Failure<BookingDto>(BookingErrors.ZoneNotFound);
        if (r.People > zone.Capacity) throw BookingText.Field("people", $"Caben hasta {zone.Capacity} personas");

        var now = BookingText.Now(clock);
        var today = DateOnly.FromDateTime(now.DateTime);
        if ((await BookingText.ArrearsAsync(rules, finance, me, today, ct)).Blocked) return Result.Failure<BookingDto>(BookingErrors.Arrears);

        var date = r.Date!.Value;
        var hour = r.Hour!.Value;
        var monthStart = new DateOnly(date.Year, date.Month, 1);
        var active = await repo.ActiveAsync(zone.Id, monthStart < today ? monthStart : today, monthStart.AddMonths(1).AddDays(-1), ct);
        if (BookingRules.BrokenRule(zone, date, today, active.Where(b => b.UnitId == me.UnitId)) is not null) throw BookingText.Field("date", "Elige otro día");
        var closures = await repo.ClosuresAsync(me.ComplexId, zone.Id, date, date, ct);
        switch (BookingRules.StateOf(zone, date, hour, now, closures, active))
        {
            case BlockState.Taken: return Result.Failure<BookingDto>(new Error(ErrorKind.Conflict, BookingErrors.Taken));
            case BlockState.Unavailable: throw BookingText.Field("date", "Ese bloque no está disponible. Elige otro.");
        }

        var booking = new Booking
        {
            ComplexId = me.ComplexId, ZoneId = zone.Id, UnitId = me.UnitId, BookedByUserId = user.UserId!.Value, BookedByName = me.FullName,
            Date = date, Hour = hour, EndHour = hour + zone.BlockHours, People = r.People!.Value,
            Note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim(), CancelHours = zone.CancelHours, FeeAmount = zone.CanonAmount,
            Status = zone.RequiresApproval ? BookingStatus.Pending : BookingStatus.Confirmed, CreatedAt = clock.GetUtcNow(),
        };
        repo.Add(booking);
        await repo.SaveChangesAsync(ct);
        if (booking.Status == BookingStatus.Pending) await notifier.RequestedAsync(booking, zone.Name, ct);
        var labels = await BookingText.UnitLabelsAsync(residents, me.ComplexId, ct);
        return Result.Success(BookingText.ToDto(booking, zone.Name, labels.GetValueOrDefault(me.UnitId, ""), clock.GetUtcNow()));
    }
}

/// <summary>CU-1.07.10: las reservas de la unidad; la pantalla las separa en «Próximas» y «Pasadas y canceladas».</summary>
public sealed record GetMyBookingsQuery(Guid? UnitId) : IRequest<Result<IReadOnlyList<BookingDto>>>;

public sealed class GetMyBookingsHandler(IBookingRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyBookingsQuery, Result<IReadOnlyList<BookingDto>>>
{
    public async Task<Result<IReadOnlyList<BookingDto>>> Handle(GetMyBookingsQuery r, CancellationToken ct)
    {
        var me = await BookingText.HomeAsync(residents, user, r.UnitId, ct);
        if (me is null) return Result.Failure<IReadOnlyList<BookingDto>>(BookingErrors.NoHome);
        var zones = (await repo.ZonesAsync(me.ComplexId, ct)).ToDictionary(z => z.Id, z => z.Name);
        var labels = await BookingText.UnitLabelsAsync(residents, me.ComplexId, ct);
        var now = clock.GetUtcNow();
        IReadOnlyList<BookingDto> list = (await repo.OfUnitAsync(me.UnitId, ct))
            .Select(b => BookingText.ToDto(b, zones.GetValueOrDefault(b.ZoneId, ""), labels.GetValueOrDefault(b.UnitId, ""), now)).ToList();
        return Result.Success(list);
    }
}

/// <summary>CU-1.07.10: solo antes del plazo; el bloque queda libre.</summary>
public sealed record CancelMyBookingCommand(Guid Id) : IRequest<Result>;

public sealed class CancelMyBookingHandler(IBookingRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CancelMyBookingCommand, Result>
{
    public async Task<Result> Handle(CancelMyBookingCommand r, CancellationToken ct)
    {
        if (user.UserId is not { } uid) return Result.Failure(BookingErrors.NoHome);
        var b = await repo.GetAsync(r.Id, ct);
        // Una reserva de otra unidad responde igual que una que no existe.
        if (b is null || !(await residents.OfUserAsync(uid, ct)).Any(x => x.UnitId == b.UnitId && x.LivesInUnit)) return Result.Failure(BookingErrors.NotFound);
        if (!b.Active) return Result.Failure(BookingErrors.NotActive);
        var now = clock.GetUtcNow();
        if (!BookingRules.CanCancel(b, now)) return Result.Failure(BookingErrors.TooLate(b.CancelHours));
        b.Status = BookingStatus.Cancelled;
        b.Reason = "Cancelaste la reserva";
        b.ClosedAt = now;
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>A6 Zonas comunes: zonas y fechas bloqueadas de hoy en adelante.</summary>
public sealed record GetAdminZonesQuery(Guid ComplexId) : IRequest<Result<AdminZonesDto>>;

public sealed class GetAdminZonesHandler(IBookingRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetAdminZonesQuery, Result<AdminZonesDto>>
{
    public async Task<Result<AdminZonesDto>> Handle(GetAdminZonesQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<AdminZonesDto>(access.Error!);
        var zones = (await repo.ZonesAsync(r.ComplexId, ct)).OrderBy(z => z.CreatedAt).ToList();
        var names = zones.ToDictionary(z => z.Id, z => z.Name);
        var closures = (await repo.ClosuresAsync(r.ComplexId, null, BookingText.Today(clock), DateOnly.MaxValue, ct))
            .OrderBy(c => c.From).Select(c => new ClosureDto(c.Id, c.ZoneId, names.GetValueOrDefault(c.ZoneId, ""), c.From, c.To, c.Reason)).ToList();
        return Result.Success(new AdminZonesDto(zones.Select(BookingText.ToDto).ToList(), closures));
    }
}

public sealed record GetAdminZoneQuery(Guid ComplexId, Guid ZoneId) : IRequest<Result<ZoneDto>>;

public sealed class GetAdminZoneHandler(IBookingRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<GetAdminZoneQuery, Result<ZoneDto>>
{
    public async Task<Result<ZoneDto>> Handle(GetAdminZoneQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ZoneDto>(access.Error!);
        var zone = await repo.GetZoneAsync(r.ZoneId, ct);
        return zone is null || zone.ComplexId != r.ComplexId ? Result.Failure<ZoneDto>(BookingErrors.ZoneNotFound) : Result.Success(BookingText.ToDto(zone));
    }
}

/// <summary>CU-1.07.13: crear (sin <c>ZoneId</c>) o editar una zona. Los cambios aplican a las reservas nuevas.</summary>
public sealed record SaveZoneCommand(
    Guid ComplexId, Guid? ZoneId, string? Name, int? Capacity, int BlockHours, int NoticeDays, int CancelHours, int MaxPerMonth,
    bool RequiresApproval, IReadOnlyList<ZoneDayDto>? Schedule, decimal? CanonAmount = null) : IRequest<Result<ZoneDto>>;

public sealed class SaveZoneValidator : AbstractValidator<SaveZoneCommand>
{
    public SaveZoneValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Escribe el nombre").MaximumLength(60).WithMessage("Escribe hasta 60 caracteres");
        RuleFor(x => x.Capacity).Must(c => c is > 0).WithMessage("Escribe cuántas personas caben");
        RuleFor(x => x.BlockHours).InclusiveBetween(1, 12).WithMessage("Elige la duración del bloque");
        RuleFor(x => x.NoticeDays).InclusiveBetween(0, 60).WithMessage("Elige la antelación");
        RuleFor(x => x.CancelHours).InclusiveBetween(0, 240).WithMessage("Elige el plazo para cancelar");
        RuleFor(x => x.MaxPerMonth).InclusiveBetween(1, 31).WithMessage("Elige el máximo al mes");
        RuleFor(x => x.CanonAmount).Must(c => c is null or > 0 and <= 100_000_000).WithMessage("Escribe un canon mayor que cero o déjalo vacío");
        RuleFor(x => x.Schedule).NotEmpty().WithMessage("Abre al menos un día");
        RuleForEach(x => x.Schedule).Must((x, d) => d.Closes - d.Opens >= x.BlockHours)
            .WithMessage(x => $"Debe caber al menos un bloque de {(x.BlockHours == 1 ? "1 hora" : $"{x.BlockHours} horas")}");
        RuleForEach(x => x.Schedule).Must(d => d.Day is >= 0 and <= 6 && d.Opens is >= 0 and <= 24 && d.Closes is >= 0 and <= 24)
            .WithMessage("Revisa el horario");
    }
}

public sealed class SaveZoneHandler(IBookingRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<SaveZoneCommand, Result<ZoneDto>>
{
    public async Task<Result<ZoneDto>> Handle(SaveZoneCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ZoneDto>(access.Error!);
        var now = clock.GetUtcNow();
        BookingZone zone;
        if (r.ZoneId is { } id)
        {
            var found = await repo.GetZoneAsync(id, ct);
            if (found is null || found.ComplexId != r.ComplexId) return Result.Failure<ZoneDto>(BookingErrors.ZoneNotFound);
            zone = found;
        }
        else
        {
            zone = new BookingZone { ComplexId = r.ComplexId, Name = "", CreatedAt = now };
            repo.Add(zone);
        }
        zone.Name = r.Name!.Trim();
        zone.Capacity = r.Capacity!.Value;
        zone.BlockHours = r.BlockHours;
        zone.NoticeDays = r.NoticeDays;
        zone.CancelHours = r.CancelHours;
        zone.MaxPerMonth = r.MaxPerMonth;
        zone.RequiresApproval = r.RequiresApproval;
        zone.CanonAmount = r.CanonAmount ?? 0;
        zone.Schedule = r.Schedule!.DistinctBy(d => d.Day).Select(d => new ZoneDay { Day = d.Day, Opens = d.Opens, Closes = d.Closes }).ToList();
        zone.UpdatedAt = now;
        await repo.SaveChangesAsync(ct);
        return Result.Success(BookingText.ToDto(zone));
    }
}

/// <summary>
/// CU-1.07.14: nadie reserva esos días. Las reservas activas se cancelan con el motivo y se avisa a cada residente;
/// si hay alguna, la administradora confirma primero (<c>Confirm</c>).
/// </summary>
public sealed record CloseZoneCommand(Guid ComplexId, Guid ZoneId, DateOnly? From, DateOnly? To, string? Reason, bool Confirm) : IRequest<Result<ClosureResultDto>>;

public sealed class CloseZoneValidator : AbstractValidator<CloseZoneCommand>
{
    public CloseZoneValidator()
    {
        RuleFor(x => x.From).NotNull().WithMessage("Elige la fecha");
        RuleFor(x => x.To).Must((x, to) => to is null || x.From is null || to >= x.From).WithMessage("Debe ser igual o después de «Desde»");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Escribe el motivo. Lo ven los residentes").MaximumLength(120).WithMessage("Escribe hasta 120 caracteres");
    }
}

public sealed class CloseZoneHandler(IBookingRepository repo, IResidentialRepository complexes, IBookingNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CloseZoneCommand, Result<ClosureResultDto>>
{
    public async Task<Result<ClosureResultDto>> Handle(CloseZoneCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ClosureResultDto>(access.Error!);
        var zone = await repo.GetZoneAsync(r.ZoneId, ct);
        if (zone is null || zone.ComplexId != r.ComplexId) return Result.Failure<ClosureResultDto>(BookingErrors.ZoneNotFound);
        var from = r.From!.Value;
        if (from < BookingText.Today(clock)) throw BookingText.Field("from", "Elige hoy o una fecha futura");
        var to = r.To ?? from;
        var reason = r.Reason!.Trim();

        var affected = await repo.ActiveAsync(zone.Id, from, to, ct);
        if (affected.Count > 0 && !r.Confirm) return Result.Failure<ClosureResultDto>(BookingErrors.Affected(affected.Count));

        var now = clock.GetUtcNow();
        var closure = new ZoneClosure { ComplexId = r.ComplexId, ZoneId = zone.Id, From = from, To = to, Reason = reason, CreatedAt = now };
        repo.Add(closure);
        foreach (var b in affected)
        {
            b.Status = BookingStatus.Cancelled;
            b.Reason = $"Cancelada por la administración: {reason}";
            b.ClosedAt = now;
        }
        await repo.SaveChangesAsync(ct);
        foreach (var b in affected) await notifier.CancelledByClosureAsync(b, zone.Name, reason, ct);
        return Result.Success(new ClosureResultDto(new ClosureDto(closure.Id, zone.Id, zone.Name, from, to, reason), affected.Count));
    }
}

/// <summary>CU-1.07.14: quitar el bloqueo (las reservas canceladas no vuelven) o deshacer la quitada en los 15 s siguientes.</summary>
public sealed record RemoveClosureCommand(Guid ComplexId, Guid ClosureId, bool Restore) : IRequest<Result>;

public sealed class RemoveClosureHandler(IBookingRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<RemoveClosureCommand, Result>
{
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(15);

    public async Task<Result> Handle(RemoveClosureCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var c = await repo.GetClosureAsync(r.ClosureId, ct);
        if (c is null || c.ComplexId != r.ComplexId) return Result.Failure(BookingErrors.ClosureNotFound);
        var now = clock.GetUtcNow();
        if (r.Restore)
        {
            if (c.RemovedAt is not { } at || now - at > Window) return Result.Failure(BookingErrors.CannotRestore);
            c.RemovedAt = null;
        }
        else
        {
            if (c.RemovedAt is not null) return Result.Failure(BookingErrors.ClosureNotFound);
            c.RemovedAt = now;
        }
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}
