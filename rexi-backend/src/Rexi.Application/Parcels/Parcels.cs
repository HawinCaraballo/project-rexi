using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Gate;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Gate;
using Rexi.Domain.Parcels;
using Rexi.Domain.Visitors;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Parcels;

internal static class ParcelText
{
    public static ParcelDto ToDto(Parcel p, IReadOnlyDictionary<Guid, string> units) => new(
        p.Id, p.UnitId, p.UnitId is { } u ? units.GetValueOrDefault(u) : null, p.Kind, p.Sender, p.Recipient, p.ArrivedAt,
        p.ReminderSentAt is not null, p.PhotoKey is not null,
        p.Delivery is { UndoneAt: null } d ? new ParcelDeliveredDto(d.Id, d.ReceivedBy, d.At, d.Method) : null);

    public static async Task<Dictionary<Guid, string>> UnitsAsync(IGateRepository gate, Guid complexId, CancellationToken ct) =>
        (await gate.UnitsAsync(complexId, ct)).ToDictionary(u => u.Id, u => u.Label);

    public static string Digits(string? s) => new((s ?? "").Where(char.IsDigit).ToArray());

    /// <summary>Crea el código de retiro de la unidad la primera vez que tiene una encomienda.</summary>
    public static async Task EnsureCodeAsync(IParcelRepository repo, Guid complexId, Guid unitId, DateTimeOffset now, CancellationToken ct)
    {
        if (await repo.GetCodeAsync(unitId, ct) is not null) return;
        repo.Add(new ParcelPickupCode { UnitId = unitId, ComplexId = complexId, Code = RandomNumberGenerator.GetInt32(0, 10_000).ToString("D4"), CreatedAt = now });
    }

    public static Error? Complex(ICurrentUser user, out Guid complexId)
    {
        complexId = user.ComplexId ?? Guid.Empty;
        return user.ComplexId is null ? GateErrors.NoComplex : null;
    }
}

/// <summary>CU-1.07.02: vistas «Por entregar» (de todos los turnos), «Sin unidad» y «Entregadas hoy» (día de Bogotá).</summary>
public sealed record ListParcelsQuery(ParcelView View) : IRequest<Result<IReadOnlyList<ParcelDto>>>;

public sealed class ListParcelsHandler(IParcelRepository repo, IGateRepository gate, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ListParcelsQuery, Result<IReadOnlyList<ParcelDto>>>
{
    public async Task<Result<IReadOnlyList<ParcelDto>>> Handle(ListParcelsQuery r, CancellationToken ct)
    {
        if (ParcelText.Complex(user, out var complexId) is { } error) return Result.Failure<IReadOnlyList<ParcelDto>>(error);
        var units = await ParcelText.UnitsAsync(gate, complexId, ct);
        IEnumerable<Parcel> list;
        if (r.View == ParcelView.DeliveredToday)
        {
            var today = DateOnly.FromDateTime(Colombia.Local(clock.GetUtcNow()).DateTime);
            var from = Colombia.At(today, TimeOnly.MinValue).ToUniversalTime();
            list = (await repo.DeliveredAsync(complexId, from, from.AddDays(1), ct)).OrderByDescending(p => p.Delivery!.At);
        }
        else
        {
            var pending = await repo.PendingAsync(complexId, ct);
            list = pending.Where(p => (p.UnitId is null) == (r.View == ParcelView.Unassigned)).OrderBy(p => p.ArrivedAt);
        }
        return Result.Success<IReadOnlyList<ParcelDto>>(list.Select(p => ParcelText.ToDto(p, units)).ToList());
    }
}

/// <summary>CU-1.07.01: registrar la llegada. Con unidad se avisa al residente con su código; sin unidad queda en «Sin unidad».</summary>
public sealed record RegisterParcelCommand(Guid? UnitId, string? Recipient, ParcelKind? Kind, string? Sender, Stream? Photo, string? PhotoExtension)
    : IRequest<Result<ParcelDto>>;

public sealed class RegisterParcelValidator : AbstractValidator<RegisterParcelCommand>
{
    public RegisterParcelValidator()
    {
        RuleFor(x => x.Kind).NotNull().WithMessage("Elige el tipo");
        RuleFor(x => x.Recipient).Must(r => !string.IsNullOrWhiteSpace(r)).When(x => x.UnitId is null).WithMessage("Escribe a quién va dirigida");
        RuleFor(x => x.Recipient).MaximumLength(120);
        RuleFor(x => x.Sender).MaximumLength(120);
    }
}

public sealed class RegisterParcelHandler(IParcelRepository repo, IGateRepository gate, IStorageService storage, IParcelNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<RegisterParcelCommand, Result<ParcelDto>>
{
    public async Task<Result<ParcelDto>> Handle(RegisterParcelCommand r, CancellationToken ct)
    {
        if (ParcelText.Complex(user, out var complexId) is { } error) return Result.Failure<ParcelDto>(error);
        var units = await ParcelText.UnitsAsync(gate, complexId, ct);
        if (r.UnitId is { } u && !units.ContainsKey(u))
            throw new ValidationException(new Dictionary<string, string[]> { ["unitId"] = ["Elige la unidad"] });
        var now = clock.GetUtcNow();
        var photo = r.Photo is null ? null : await storage.SaveAsync(r.Photo, "encomiendas", r.PhotoExtension ?? "", ct);
        var parcel = new Parcel
        {
            ComplexId = complexId,
            UnitId = r.UnitId,
            Recipient = r.UnitId is null ? r.Recipient!.Trim() : null,
            Kind = r.Kind!.Value,
            Sender = string.IsNullOrWhiteSpace(r.Sender) ? null : r.Sender.Trim(),
            PhotoKey = photo,
            ArrivedAt = now,
            RegisteredBy = user.UserId ?? Guid.Empty,
        };
        repo.Add(parcel);
        if (parcel.UnitId is { } unitId) await ParcelText.EnsureCodeAsync(repo, complexId, unitId, now, ct);
        await repo.SaveChangesAsync(ct);
        if (parcel.UnitId is { } id) await notifier.ArrivedAsync(parcel, units[id], ct);
        return Result.Success(ParcelText.ToDto(parcel, units));
    }
}

/// <summary>CU-1.07.06: asignar la unidad a una «sin unidad». Pasa a «Por entregar» y se avisa al residente.</summary>
public sealed record AssignParcelUnitCommand(Guid Id, Guid? UnitId) : IRequest<Result<ParcelDto>>;

public sealed class AssignParcelUnitHandler(IParcelRepository repo, IGateRepository gate, IParcelNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<AssignParcelUnitCommand, Result<ParcelDto>>
{
    public async Task<Result<ParcelDto>> Handle(AssignParcelUnitCommand r, CancellationToken ct)
    {
        if (ParcelText.Complex(user, out var complexId) is { } error) return Result.Failure<ParcelDto>(error);
        var units = await ParcelText.UnitsAsync(gate, complexId, ct);
        if (r.UnitId is not { } unitId || !units.ContainsKey(unitId))
            throw new ValidationException(new Dictionary<string, string[]> { ["unitId"] = ["Elige la unidad"] });
        var parcel = await repo.GetAsync(r.Id, ct);
        if (parcel is null || parcel.ComplexId != complexId || parcel.DeliveryId is not null) return Result.Failure<ParcelDto>(ParcelErrors.NotFound);
        if (parcel.UnitId is not null) return Result.Failure<ParcelDto>(ParcelErrors.AlreadyAssigned);
        parcel.UnitId = unitId;
        await ParcelText.EnsureCodeAsync(repo, complexId, unitId, clock.GetUtcNow(), ct);
        await repo.SaveChangesAsync(ct);
        await notifier.ArrivedAsync(parcel, units[unitId], ct);
        return Result.Success(ParcelText.ToDto(parcel, units));
    }
}

/// <summary>Para abrir «Entregar a {unidad}»: cuántas hay, si el código está bloqueado y los residentes que pueden recibir con documento.</summary>
public sealed record GetParcelUnitQuery(Guid UnitId) : IRequest<Result<ParcelUnitDto>>;

public sealed class GetParcelUnitHandler(IParcelRepository repo, IGateRepository gate, ICurrentUser user)
    : IRequestHandler<GetParcelUnitQuery, Result<ParcelUnitDto>>
{
    public async Task<Result<ParcelUnitDto>> Handle(GetParcelUnitQuery r, CancellationToken ct)
    {
        if (ParcelText.Complex(user, out var complexId) is { } error) return Result.Failure<ParcelUnitDto>(error);
        var units = await ParcelText.UnitsAsync(gate, complexId, ct);
        if (!units.TryGetValue(r.UnitId, out var label)) return Result.Failure<ParcelUnitDto>(ParcelErrors.NotFound);
        var pending = await repo.PendingOfUnitAsync(r.UnitId, ct);
        var code = await repo.GetCodeAsync(r.UnitId, ct);
        var attempts = code?.FailedAttempts ?? 0;
        var people = (await gate.PeopleAsync(complexId, r.UnitId, ct)).Select(p => new ParcelPersonDto(p.Id, p.Name)).OrderBy(p => p.Name).ToList();
        return Result.Success(new ParcelUnitDto(r.UnitId, label, pending.Count, attempts >= ParcelErrors.MaxAttempts,
            Math.Max(0, ParcelErrors.MaxAttempts - attempts), people));
    }
}

/// <summary>
/// CU-1.07.04 y .05: entrega todas las pendientes de la unidad a la vez, con el código de retiro (puede recibir otra persona)
/// o comparando el documento de un residente. El backend compara el código; la web nunca lo recibe.
/// Queda en la bitácora a nombre del vigilante, con «Deshacer», y se avisa al residente.
/// </summary>
public sealed record DeliverParcelsCommand(Guid UnitId, ParcelDeliveryMethod Method, string? Code, string? ReceivedBy, Guid? PersonId, string? Document)
    : IRequest<Result<ParcelDeliveryDto>>;

public sealed class DeliverParcelsHandler(IParcelRepository repo, IGateRepository gate, IParcelNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<DeliverParcelsCommand, Result<ParcelDeliveryDto>>
{
    public async Task<Result<ParcelDeliveryDto>> Handle(DeliverParcelsCommand r, CancellationToken ct)
    {
        if (ParcelText.Complex(user, out var complexId) is { } error) return Result.Failure<ParcelDeliveryDto>(error);
        var units = await ParcelText.UnitsAsync(gate, complexId, ct);
        if (!units.TryGetValue(r.UnitId, out var label)) return Result.Failure<ParcelDeliveryDto>(ParcelErrors.NotFound);
        var pending = await repo.PendingOfUnitAsync(r.UnitId, ct);
        if (pending.Count == 0) return Result.Failure<ParcelDeliveryDto>(ParcelErrors.NothingToDeliver);

        string receivedBy;
        var errors = new Dictionary<string, string[]>();
        if (r.Method == ParcelDeliveryMethod.Code)
        {
            var code = await repo.GetCodeAsync(r.UnitId, ct);
            if (code is null || code.FailedAttempts >= ParcelErrors.MaxAttempts) return Result.Failure<ParcelDeliveryDto>(ParcelErrors.Locked(label));
            if (ParcelText.Digits(r.Code) != code.Code)
            {
                code.FailedAttempts++;
                await repo.SaveChangesAsync(ct);
                var left = ParcelErrors.MaxAttempts - code.FailedAttempts;
                if (left == 0) return Result.Failure<ParcelDeliveryDto>(ParcelErrors.Locked(label));
                errors["code"] = [$"El código no coincide. {(left == 1 ? "Queda 1 intento" : $"Quedan {left} intentos")}"];
            }
            if (string.IsNullOrWhiteSpace(r.ReceivedBy)) errors["receivedBy"] = ["Escribe el nombre de quien recibe"];
            if (errors.Count > 0) throw new ValidationException(errors);
            code.FailedAttempts = 0;
            receivedBy = r.ReceivedBy!.Trim();
        }
        else
        {
            var person = r.PersonId is { } pid ? (await gate.PeopleAsync(complexId, r.UnitId, ct)).FirstOrDefault(p => p.Id == pid) : null;
            if (person is null) throw new ValidationException(new Dictionary<string, string[]> { ["personId"] = ["Elige quién recibe"] });
            if (ParcelText.Digits(r.Document) != ParcelText.Digits(person.Document))
                throw new ValidationException(new Dictionary<string, string[]> { ["document"] = ["El documento no coincide con el de ese residente"] });
            receivedBy = person.Name;
        }

        var now = clock.GetUtcNow();
        var how = r.Method == ParcelDeliveryMethod.Code ? "Con código" : "Con documento";
        var log = new GateEvent
        {
            ComplexId = complexId, UnitId = r.UnitId, Kind = GateEventKind.Parcel, Who = $"{receivedBy} | {how}", UnitLabel = label,
            Note = pending.Count == 1 ? "1 encomienda entregada" : $"{pending.Count} encomiendas entregadas", GuardUserId = user.UserId ?? Guid.Empty, At = now,
        };
        var delivery = new ParcelDelivery
        {
            ComplexId = complexId, UnitId = r.UnitId, ReceivedBy = receivedBy, Method = r.Method, GuardUserId = log.GuardUserId, At = now, GateEventId = log.Id,
        };
        gate.Add(log);
        repo.Add(delivery);
        foreach (var p in pending) p.DeliveryId = delivery.Id;
        await repo.SaveChangesAsync(ct);
        await notifier.DeliveredAsync(delivery, label, pending.Count, ct);
        return Result.Success(new ParcelDeliveryDto(delivery.Id, label, receivedBy, pending.Count, r.Method));
    }
}

/// <summary>«Deshacer» la entrega (E00, CU-1.00.06): las encomiendas vuelven a «Por entregar» y el registro de la bitácora queda deshecho.</summary>
public sealed record UndoParcelDeliveryCommand(Guid Id) : IRequest<Result>;

public sealed class UndoParcelDeliveryHandler(IParcelRepository repo, IGateRepository gate, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UndoParcelDeliveryCommand, Result>
{
    public async Task<Result> Handle(UndoParcelDeliveryCommand r, CancellationToken ct)
    {
        if (ParcelText.Complex(user, out var complexId) is { } error) return Result.Failure(error);
        var d = await repo.GetDeliveryAsync(r.Id, ct);
        if (d is null || d.ComplexId != complexId || d.GuardUserId != user.UserId) return Result.Failure(ParcelErrors.NotFound);
        var now = clock.GetUtcNow();
        if (d.UndoneAt is not null || now - d.At > UndoGateEventHandler.Window) return Result.Failure(ParcelErrors.CannotUndo);
        d.UndoneAt = now;
        foreach (var p in await repo.OfDeliveryAsync(d.Id, ct)) p.DeliveryId = null;
        if (await gate.GetEventAsync(d.GateEventId, ct) is { } e) e.UndoneAt = now;
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>CU-1.07.03: las encomiendas de la unidad del residente en portería y su código de retiro (C1 Inicio).</summary>
public sealed record GetMyParcelsQuery(Guid? UnitId) : IRequest<Result<MyParcelsDto>>;

public sealed class GetMyParcelsHandler(IParcelRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyParcelsQuery, Result<MyParcelsDto>>
{
    public async Task<Result<MyParcelsDto>> Handle(GetMyParcelsQuery r, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, r.UnitId, ct);
        if (me is null) return Result.Failure<MyParcelsDto>(ParcelErrors.NoHome);
        var pending = (await repo.PendingOfUnitAsync(me.UnitId, ct)).OrderByDescending(p => p.ArrivedAt).ToList();
        string? code = null;
        if (pending.Count > 0)
        {
            await ParcelText.EnsureCodeAsync(repo, me.ComplexId, me.UnitId, clock.GetUtcNow(), ct);
            await repo.SaveChangesAsync(ct);
            code = (await repo.GetCodeAsync(me.UnitId, ct))?.Code;
        }
        return Result.Success(new MyParcelsDto(me.UnitId, pending.Select(p => new MyParcelDto(p.Kind, p.Sender, p.ArrivedAt)).ToList(), code));
    }
}

/// <summary>CU-1.07.07: a los 3 días sin recoger, un recordatorio; la encomienda sigue por entregar y queda registrado.</summary>
public sealed record SendParcelRemindersCommand : IRequest<int>;

public sealed class SendParcelRemindersHandler(IParcelRepository repo, IParcelNotifier notifier, TimeProvider clock) : IRequestHandler<SendParcelRemindersCommand, int>
{
    public static readonly TimeSpan After = TimeSpan.FromDays(3);

    public async Task<int> Handle(SendParcelRemindersCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var due = await repo.DueForReminderAsync(now - After, ct);
        foreach (var p in due)
        {
            await notifier.ReminderAsync(p, ct);
            p.ReminderSentAt = now;
        }
        if (due.Count > 0) await repo.SaveChangesAsync(ct);
        return due.Count;
    }
}
