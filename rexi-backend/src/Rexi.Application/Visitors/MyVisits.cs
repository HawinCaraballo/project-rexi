using Rexi.Application.Residential.Residents;
using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Visitors;

public static class VisitErrors
{
    public static readonly Error NoUnit = new(ErrorKind.Forbidden, "Solo quien vive en la unidad registra visitantes");
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esta visita ya no existe");
    public static readonly Error Cancelled = new(ErrorKind.Conflict, "La visita está cancelada.");
    public static readonly Error CannotExtend = new(ErrorKind.Validation, "Ya cumplió el máximo de 24 horas. Si vuelve a venir, regístralo de nuevo.");
}

internal static class MyVisit
{
    public static async Task<(Visit?, Error?)> LoadAsync(IResidentialRepository repo, IVisitRepository visits, ICurrentUser user, Guid id, CancellationToken ct)
    {
        var home = user.UserId is { } uid ? await repo.GetResidencyAsync(uid, ct) : null;
        if (home is null) return (null, VisitErrors.NoUnit);
        var v = await visits.GetAsync(id, ct);
        // Una visita de otra unidad responde igual que una que no existe.
        return v is null || v.UnitId != home.UnitId ? (null, VisitErrors.NotFound) : (v, null);
    }
}

/// <summary>Reglas del conjunto y cupos libres ahora, para el formulario (CU-1.04.01).</summary>
public sealed record GetVisitorRulesQuery : IRequest<Result<VisitorRulesDto>>;

public sealed class GetVisitorRulesHandler(IResidentialRepository repo, IVisitRepository visits, IResidentRepository residents, ICurrentUser user)
    : IRequestHandler<GetVisitorRulesQuery, Result<VisitorRulesDto>>
{
    public async Task<Result<VisitorRulesDto>> Handle(GetVisitorRulesQuery request, CancellationToken ct)
    {
        var home = user.UserId is { } uid ? await repo.GetResidencyAsync(uid, ct) : null;
        if (home is null || !await ResidentRole.LivesThereAsync(residents, user.UserId!.Value, home.UnitId, ct)) return Result.Failure<VisitorRulesDto>(VisitErrors.NoUnit);
        var used = await visits.CountParkedAsync(home.ComplexId, ct);
        return Result.Success(new VisitorRulesDto(VisitorDefaults.MaxHours, VisitorDefaults.ParkingTotal, used, VisitorDefaults.RequireDocument));
    }
}

/// <summary>CU-1.04.07: visitas de la unidad, por grupo, de la más reciente a la más antigua.</summary>
public sealed record GetMyVisitsQuery(VisitGroup? Group) : IRequest<Result<IReadOnlyList<VisitDto>>>;

public sealed class GetMyVisitsHandler(IResidentialRepository repo, IVisitRepository visits, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyVisitsQuery, Result<IReadOnlyList<VisitDto>>>
{
    public async Task<Result<IReadOnlyList<VisitDto>>> Handle(GetMyVisitsQuery request, CancellationToken ct)
    {
        var home = user.UserId is { } uid ? await repo.GetResidencyAsync(uid, ct) : null;
        if (home is null || !await ResidentRole.LivesThereAsync(residents, user.UserId!.Value, home.UnitId, ct)) return Result.Failure<IReadOnlyList<VisitDto>>(VisitErrors.NoUnit);
        var now = clock.GetUtcNow();
        var list = (await visits.GetForUnitAsync(home.UnitId, ct)).Select(v => v.ToDto(now));
        if (request.Group is { } g) list = list.Where(v => v.Group == g);
        return Result.Success<IReadOnlyList<VisitDto>>(list.ToList());
    }
}

public sealed record GetMyVisitQuery(Guid Id) : IRequest<Result<VisitDto>>;

public sealed class GetMyVisitHandler(IResidentialRepository repo, IVisitRepository visits, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyVisitQuery, Result<VisitDto>>
{
    public async Task<Result<VisitDto>> Handle(GetMyVisitQuery request, CancellationToken ct)
    {
        var (v, error) = await MyVisit.LoadAsync(repo, visits, user, request.Id, ct);
        return error is not null ? Result.Failure<VisitDto>(error) : Result.Success(v!.ToDto(clock.GetUtcNow()));
    }
}

/// <summary>
/// CU-1.04.01 y .02: registrar una visita puntual (día y hora en Bogotá más la duración) o frecuente (días y franja).
/// El cupo no se reserva: se ocupa al entrar. Sin cobro.
/// </summary>
public sealed record CreateVisitCommand(
    VisitKind? Kind, string? VisitorName, string? VisitorDocument, string? Plate,
    DateOnly? Date, TimeOnly? Time, int? DurationHours,
    IReadOnlyList<int>? Days, TimeOnly? From, TimeOnly? To, DateOnly? EndDate) : IRequest<Result<VisitDto>>;

public sealed class CreateVisitValidator : AbstractValidator<CreateVisitCommand>
{
    public CreateVisitValidator(TimeProvider clock)
    {
        RuleFor(x => x.Kind).NotNull().WithMessage("Elige el tipo de visita");
        RuleFor(x => x.VisitorName).NotEmpty().WithMessage("Escribe el nombre del visitante").MaximumLength(80);
        RuleFor(x => x.VisitorDocument).NotEmpty().When(_ => VisitorDefaults.RequireDocument).WithMessage("El conjunto pide el documento del visitante");
        RuleFor(x => x.VisitorDocument).MaximumLength(20);
        RuleFor(x => x.Plate).MaximumLength(10);
        When(x => x.Kind == VisitKind.OneTime, () =>
        {
            RuleFor(x => x.Date).Cascade(CascadeMode.Stop).NotNull().WithMessage("Elige el día")
                .Must(d => d >= Today(clock)).WithMessage("Elige hoy o un día futuro");
            RuleFor(x => x.Time).Cascade(CascadeMode.Stop).NotNull().WithMessage("Elige la hora de llegada")
                // Cinco minutos de gracia (*Supuesto*): el formulario arranca con la hora actual y el envío llega después.
                .Must((x, t) => x.Date != Today(clock) || t!.Value >= TimeOnly.FromDateTime(Colombia.Local(clock.GetUtcNow()).DateTime).AddMinutes(-5))
                .WithMessage(_ => $"Esa hora ya pasó. Ahora son las {Now(clock)}");
            RuleFor(x => x.DurationHours).Must(h => h is { } v && VisitorDefaults.Durations.Contains(v) && v <= VisitorDefaults.MaxHours)
                .WithMessage($"Máximo {VisitorDefaults.MaxHours} horas");
        });
        When(x => x.Kind == VisitKind.Frequent, () =>
        {
            RuleFor(x => x.Days).Must(d => d is { Count: > 0 } && d.All(x => x is >= 0 and <= 6)).WithMessage("Elige al menos un día");
            RuleFor(x => x.From).NotNull().WithMessage("Elige la hora de inicio");
            RuleFor(x => x.To).Cascade(CascadeMode.Stop).NotNull().WithMessage("Elige la hora de fin")
                .Must((x, t) => t != x.From).WithMessage("Debe ser distinta de la hora de inicio");
            RuleFor(x => x.EndDate).Must(d => d is null || d >= Today(clock)).WithMessage("Elige hoy o un día futuro");
        });
    }

    private static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(Colombia.Local(clock.GetUtcNow()).DateTime);

    private static string Now(TimeProvider clock) => Colombia.Local(clock.GetUtcNow()).ToString("HH:mm");
}

public sealed class CreateVisitHandler(IResidentialRepository repo, IVisitRepository visits, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CreateVisitCommand, Result<VisitDto>>
{
    /// <summary>Sin O, 0, I ni 1, que se confunden al dictarlos en portería.</summary>
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<Result<VisitDto>> Handle(CreateVisitCommand r, CancellationToken ct)
    {
        var home = user.UserId is { } uid ? await repo.GetResidencyAsync(uid, ct) : null;
        if (home is null) return Result.Failure<VisitDto>(VisitErrors.NoUnit);
        // CU-1.06.12: el propietario que no vive en la unidad no registra visitantes.
        if (!await ResidentRole.LivesThereAsync(residents, user.UserId!.Value, home.UnitId, ct)) return Result.Failure<VisitDto>(VisitErrors.NoUnit);
        // Dato pendiente: el bloqueo de visitantes por mora (CU-1.04.03) llega con las reglas del conjunto (E09); apagado por defecto.
        var now = clock.GetUtcNow();
        var oneTime = r.Kind == VisitKind.OneTime;
        // Postgres guarda timestamptz solo en UTC.
        var start = (oneTime ? Colombia.At(r.Date!.Value, r.Time!.Value) : now).ToUniversalTime();
        var plate = string.IsNullOrWhiteSpace(r.Plate) ? null : Vehicle.CleanPlate(r.Plate);
        var visit = new Visit
        {
            ComplexId = home.ComplexId,
            UnitId = home.UnitId,
            ResidentUserId = user.UserId!.Value,
            Kind = r.Kind!.Value,
            VisitorName = r.VisitorName!.Trim(),
            VisitorDocument = string.IsNullOrWhiteSpace(r.VisitorDocument) ? null : r.VisitorDocument.Trim(),
            Plate = plate,
            ShortCode = await NewCodeAsync(ct),
            QrToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant(),
            StartsAt = start,
            EndsAt = oneTime ? start.AddHours(r.DurationHours!.Value) : null,
            Days = oneTime ? [] : r.Days!.Distinct().Order().ToList(),
            From = oneTime ? null : r.From,
            To = oneTime ? null : r.To,
            EndDate = oneTime ? null : r.EndDate,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = user.UserId,
        };
        visits.Add(visit);
        await visits.SaveChangesAsync(ct);
        return Result.Success(visit.ToDto(now));
    }

    private async Task<string> NewCodeAsync(CancellationToken ct)
    {
        for (;;)
        {
            var code = string.Concat(Enumerable.Range(0, 6).Select(_ => Letters[RandomNumberGenerator.GetInt32(Letters.Length)]));
            if (!await visits.ShortCodeExistsAsync(code, ct)) return code;
        }
    }
}

/// <summary>CU-1.04.05: el QR deja de servir al instante.</summary>
public sealed record CancelVisitCommand(Guid Id) : IRequest<Result<VisitDto>>;

public sealed class CancelVisitHandler(IResidentialRepository repo, IVisitRepository visits, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CancelVisitCommand, Result<VisitDto>>
{
    public async Task<Result<VisitDto>> Handle(CancelVisitCommand request, CancellationToken ct)
    {
        var (v, error) = await MyVisit.LoadAsync(repo, visits, user, request.Id, ct);
        if (error is not null) return Result.Failure<VisitDto>(error);
        var now = clock.GetUtcNow();
        v!.CancelledAt ??= now;
        v.UpdatedAt = now;
        v.UpdatedBy = user.UserId;
        await visits.SaveChangesAsync(ct);
        return Result.Success(v.ToDto(now));
    }
}

/// <summary>CU-1.04.06: extender una puntual sin pasar de 24 horas desde la entrada (o el inicio). El mismo QR sigue sirviendo.</summary>
public sealed record ExtendVisitCommand(Guid Id, DateTimeOffset? EndsAt) : IRequest<Result<VisitDto>>;

public sealed class ExtendVisitHandler(IResidentialRepository repo, IVisitRepository visits, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ExtendVisitCommand, Result<VisitDto>>
{
    public async Task<Result<VisitDto>> Handle(ExtendVisitCommand request, CancellationToken ct)
    {
        var (v, error) = await MyVisit.LoadAsync(repo, visits, user, request.Id, ct);
        if (error is not null) return Result.Failure<VisitDto>(error);
        if (v!.CancelledAt is not null) return Result.Failure<VisitDto>(VisitErrors.Cancelled);
        var now = clock.GetUtcNow();
        var cap = VisitMapping.ExtendCap(v);
        if (cap is null || request.EndsAt is not { } end || end <= now || end > cap.Value.AddSeconds(1))
            return Result.Failure<VisitDto>(VisitErrors.CannotExtend);
        v.EndsAt = end.ToUniversalTime();
        v.OverdueNotifiedAt = null;
        v.UpdatedAt = now;
        v.UpdatedBy = user.UserId;
        await visits.SaveChangesAsync(ct);
        return Result.Success(v.ToDto(now));
    }
}
