using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Bookings;

namespace Rexi.Application.Bookings;

/// <summary>Lo que comparten las acciones de la administradora sobre una reserva (E07 › CU-1.07.11 y .12).</summary>
internal static class AdminBooking
{
    public const string Unanswered = "Se canceló sola: la administración no respondió a tiempo";

    /// <summary>«Deshacer» dura 15 s en el servidor (10 s del aviso más margen), como en el resto del producto.</summary>
    public static readonly TimeSpan UndoWindow = TimeSpan.FromSeconds(15);

    public static async Task<Result<IReadOnlyList<BookingDto>>> ListAsync(
        IEnumerable<Booking> bookings, Guid complexId, IBookingRepository repo, IResidentRepository residents, DateTimeOffset now, CancellationToken ct)
    {
        var zones = (await repo.ZonesAsync(complexId, ct)).ToDictionary(z => z.Id, z => z.Name);
        var units = await BookingText.UnitLabelsAsync(residents, complexId, ct);
        IReadOnlyList<BookingDto> list = bookings
            .Select(b => BookingText.ToDto(b, zones.GetValueOrDefault(b.ZoneId, ""), units.GetValueOrDefault(b.UnitId, ""), now))
            .ToList();
        return Result.Success(list);
    }

    /// <summary>Carga la reserva del conjunto; si es una pendiente sin respuesta a tiempo, la cancela antes de seguir.</summary>
    public static async Task<Result<Booking>> LoadAsync(
        IBookingRepository repo, IBookingNotifier notifier, IResidentialRepository complexes, ICurrentUser user, Guid complexId, Guid id, DateTimeOffset now, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
        if (access.IsFailure) return Result.Failure<Booking>(access.Error!);
        var b = await repo.GetAsync(id, ct);
        if (b is null || b.ComplexId != complexId) return Result.Failure<Booking>(BookingErrors.NotFound);
        if (BookingRules.Unanswered(b, now))
        {
            await ExpireAsync(b, repo, notifier, now, ct);
            await repo.SaveChangesAsync(ct);
        }
        return Result.Success(b);
    }

    public static async Task ExpireAsync(Booking b, IBookingRepository repo, IBookingNotifier notifier, DateTimeOffset now, CancellationToken ct)
    {
        b.Status = BookingStatus.Cancelled;
        b.Reason = Unanswered;
        b.ClosedAt = now;
        var zone = await repo.GetZoneAsync(b.ZoneId, ct);
        await notifier.DecidedAsync(b, zone?.Name ?? "", ct);
    }

    /// <summary>Aplica la decisión y guarda el estado anterior para «Deshacer».</summary>
    public static async Task<Result> DecideAsync(
        Booking b, BookingStatus status, string? reason, IBookingRepository repo, IBookingNotifier notifier, DateTimeOffset now, CancellationToken ct)
    {
        b.PreviousStatus = b.Status;
        b.DecidedAt = now;
        b.Status = status;
        b.Reason = reason;
        b.ClosedAt = status is BookingStatus.Rejected or BookingStatus.Cancelled ? now : null;
        await repo.SaveChangesAsync(ct);
        var zone = await repo.GetZoneAsync(b.ZoneId, ct);
        await notifier.DecidedAsync(b, zone?.Name ?? "", ct);
        return Result.Success();
    }

    public static string Capitalized(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    public static string Lowered(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text[1..];
}

/// <summary>A6 Reservas › Por aprobar: las pendientes que aún se pueden responder, de la más próxima a la más lejana.</summary>
public sealed record GetPendingBookingsQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<BookingDto>>>;

public sealed class GetPendingBookingsHandler(IBookingRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetPendingBookingsQuery, Result<IReadOnlyList<BookingDto>>>
{
    public async Task<Result<IReadOnlyList<BookingDto>>> Handle(GetPendingBookingsQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IReadOnlyList<BookingDto>>(access.Error!);
        var now = clock.GetUtcNow();
        var pending = (await repo.PendingAsync(r.ComplexId, BookingText.Today(clock), ct))
            .Where(b => !BookingRules.Unanswered(b, now))
            .OrderBy(b => b.Date).ThenBy(b => b.Hour);
        return await AdminBooking.ListAsync(pending, r.ComplexId, repo, residents, now, ct);
    }
}

/// <summary>A6 Reservas › Calendario: las reservas activas del mes, de todas las zonas o de una.</summary>
public sealed record GetBookingCalendarQuery(Guid ComplexId, string? Month, Guid? ZoneId) : IRequest<Result<IReadOnlyList<BookingDto>>>;

public sealed class GetBookingCalendarHandler(IBookingRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetBookingCalendarQuery, Result<IReadOnlyList<BookingDto>>>
{
    public async Task<Result<IReadOnlyList<BookingDto>>> Handle(GetBookingCalendarQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IReadOnlyList<BookingDto>>(access.Error!);
        if (!DateOnly.TryParseExact($"{r.Month}-01", "yyyy-MM-dd", out var from)) throw BookingText.Field("month", "Elige el mes");
        var now = clock.GetUtcNow();
        var active = (await repo.ActiveInComplexAsync(r.ComplexId, r.ZoneId, from, from.AddMonths(1).AddDays(-1), ct))
            .Where(b => !BookingRules.Unanswered(b, now))
            .OrderBy(b => b.Date).ThenBy(b => b.Hour);
        return await AdminBooking.ListAsync(active, r.ComplexId, repo, residents, now, ct);
    }
}

/// <summary>CU-1.07.11: aprobar una pendiente. El bloque ya estaba apartado, así que no hay choque posible.</summary>
public sealed record ApproveBookingCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class ApproveBookingHandler(IBookingRepository repo, IBookingNotifier notifier, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ApproveBookingCommand, Result>
{
    public async Task<Result> Handle(ApproveBookingCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var b = await AdminBooking.LoadAsync(repo, notifier, complexes, user, r.ComplexId, r.Id, now, ct);
        if (b.IsFailure) return Result.Failure(b.Error!);
        if (b.Value!.Status != BookingStatus.Pending) return Result.Failure(BookingErrors.NotPending);
        return await AdminBooking.DecideAsync(b.Value, BookingStatus.Confirmed, null, repo, notifier, now, ct);
    }
}

/// <summary>CU-1.07.11: rechazar una pendiente con el motivo; el bloque queda libre.</summary>
public sealed record RejectBookingCommand(Guid ComplexId, Guid Id, string? Reason) : IRequest<Result>;

public sealed class RejectBookingValidator : AbstractValidator<RejectBookingCommand>
{
    public RejectBookingValidator() =>
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Escribe el motivo").MaximumLength(300).WithMessage("Escribe hasta 300 caracteres");
}

public sealed class RejectBookingHandler(IBookingRepository repo, IBookingNotifier notifier, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<RejectBookingCommand, Result>
{
    public async Task<Result> Handle(RejectBookingCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var b = await AdminBooking.LoadAsync(repo, notifier, complexes, user, r.ComplexId, r.Id, now, ct);
        if (b.IsFailure) return Result.Failure(b.Error!);
        if (b.Value!.Status != BookingStatus.Pending) return Result.Failure(BookingErrors.NotPending);
        var reason = $"Rechazada por la administración: {AdminBooking.Lowered(r.Reason!.Trim())}";
        return await AdminBooking.DecideAsync(b.Value, BookingStatus.Rejected, reason, repo, notifier, now, ct);
    }
}

/// <summary>CU-1.07.12: cancelar desde el calendario una reserva activa que aún no empieza, con el motivo.</summary>
public sealed record CancelBookingByAdminCommand(Guid ComplexId, Guid Id, string? Reason) : IRequest<Result>;

public sealed class CancelBookingByAdminValidator : AbstractValidator<CancelBookingByAdminCommand>
{
    public CancelBookingByAdminValidator() =>
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Escribe el motivo. Lo ve el residente.").MaximumLength(300).WithMessage("Escribe hasta 300 caracteres");
}

public sealed class CancelBookingByAdminHandler(IBookingRepository repo, IBookingNotifier notifier, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CancelBookingByAdminCommand, Result>
{
    public async Task<Result> Handle(CancelBookingByAdminCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var b = await AdminBooking.LoadAsync(repo, notifier, complexes, user, r.ComplexId, r.Id, now, ct);
        if (b.IsFailure) return Result.Failure(b.Error!);
        if (!b.Value!.Active) return Result.Failure(BookingErrors.NotActive);
        if (BookingRules.Start(b.Value) <= now) return Result.Failure(BookingErrors.Started);
        var reason = $"Cancelada por la administración: {AdminBooking.Capitalized(r.Reason!.Trim())}";
        return await AdminBooking.DecideAsync(b.Value, BookingStatus.Cancelled, reason, repo, notifier, now, ct);
    }
}

/// <summary>«Deshacer» de aprobar, rechazar o cancelar: vuelve al estado anterior dentro de los 15 s.</summary>
public sealed record UndoBookingDecisionCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class UndoBookingDecisionHandler(IBookingRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UndoBookingDecisionCommand, Result>
{
    public async Task<Result> Handle(UndoBookingDecisionCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var b = await repo.GetAsync(r.Id, ct);
        if (b is null || b.ComplexId != r.ComplexId) return Result.Failure(BookingErrors.NotFound);
        if (b.PreviousStatus is not { } previous || b.DecidedAt is not { } at || clock.GetUtcNow() - at > AdminBooking.UndoWindow)
            return Result.Failure(BookingErrors.CannotRestore);
        b.Status = previous;
        b.Reason = null;
        b.ClosedAt = null;
        b.PreviousStatus = null;
        b.DecidedAt = null;
        // Si otra unidad tomó el bloque que quedó libre, el índice único lo impide y responde 409.
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>Lo corre <c>UnansweredBookingsWorker</c>: cancela las pendientes sin respuesta que empiezan en 24 horas o menos.</summary>
public sealed record CancelUnansweredBookingsCommand : IRequest<int>;

public sealed class CancelUnansweredBookingsHandler(IBookingRepository repo, IBookingNotifier notifier, TimeProvider clock)
    : IRequestHandler<CancelUnansweredBookingsCommand, int>
{
    public async Task<int> Handle(CancelUnansweredBookingsCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var due = (await repo.PendingUntilAsync(BookingText.Today(clock).AddDays(2), ct)).Where(b => BookingRules.Unanswered(b, now)).ToList();
        foreach (var b in due) await AdminBooking.ExpireAsync(b, repo, notifier, now, ct);
        if (due.Count > 0) await repo.SaveChangesAsync(ct);
        return due.Count;
    }
}
