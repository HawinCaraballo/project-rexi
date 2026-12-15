using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Residential;
using Rexi.Domain.Vehicles;

namespace Rexi.Application.Vehicles;

/// <summary>Fila de la lista de la administradora (CU-1.03.06). La tarjeta nunca viaja en la lista.</summary>
public sealed record AdminVehicleDto(
    Guid Id, Guid UnitId, string TowerName, string Number, string? ResidentName, VehicleType Type, string Plate, string Brand, string Color,
    VehicleStatus Status, VehicleOrigin Origin, IReadOnlyList<VehicleAlert> Alerts, string? RejectionReason, DateTimeOffset RegisteredAt);

/// <summary>El otro vehículo activo con la misma placa (alerta de placa en otra unidad).</summary>
public sealed record OtherUnitPlateDto(Guid VehicleId, string TowerName, string Number);

/// <summary>Detalle de la administradora (CU-1.03.07 y .09). <c>CanUndo</c>: la decisión fue hace menos de un minuto.</summary>
public sealed record AdminVehicleDetailDto(
    AdminVehicleDto Vehicle, IReadOnlyList<string> ParkingSlots, OtherUnitPlateDto? OtherUnit, bool HasCard,
    DateTimeOffset? DeactivatedAt, DeactivatedBy? DeactivatedBy, bool CanUndo, DateTimeOffset? CorrectedAt, string? CorrectedReason);

public sealed record VehicleSummaryDto(int Pending);

public sealed record BatchFailureDto(Guid Id, string Reason);

/// <summary>Resultado del lote, por vehículo (CU-1.03.08).</summary>
public sealed record BatchApproveResultDto(IReadOnlyList<Guid> Approved, IReadOnlyList<BatchFailureDto> Failed);

internal static class AdminVehicleMapping
{
    public static AdminVehicleDto ToAdminDto(this AdminVehicleRow r) =>
        new(r.Vehicle.Id, r.Vehicle.UnitId, r.TowerName, r.Number, r.ResidentName, r.Vehicle.Type, r.Vehicle.Plate, r.Vehicle.Brand, r.Vehicle.Color,
            r.Vehicle.Status, r.Vehicle.Origin, r.Vehicle.Alerts, r.Vehicle.RejectionReason, r.Vehicle.CreatedAt);
}

public static class VehicleReviewErrors
{
    public static readonly Error NotPending = new(ErrorKind.Conflict, "Ese vehículo ya no está por aprobar.");
    public static readonly Error NotApproved = new(ErrorKind.Conflict, "Solo se da de baja un vehículo aprobado.");
    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer.");
    public static readonly Error NoCard = new(ErrorKind.NotFound, "Ese vehículo no tiene la foto de la tarjeta.");
}

/// <summary>Un vehículo del conjunto, con acceso de la administradora; de otro conjunto responde 404.</summary>
internal static class ComplexVehicle
{
    public static async Task<(Vehicle?, Error?)> LoadAsync(
        IResidentialRepository repo, IVehicleRepository vehicles, ICurrentUser user, Guid complexId, Guid vehicleId, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(repo, user, complexId, ct);
        if (access.IsFailure) return (null, access.Error);
        var vehicle = await vehicles.GetAsync(vehicleId, ct);
        return vehicle is null || vehicle.ComplexId != complexId ? (null, VehicleErrors.NotFound) : (vehicle, null);
    }
}

public sealed record ListComplexVehiclesQuery(Guid ComplexId, VehicleView View, Guid? TowerId, DateOnly? Since, int Page = 1, int PageSize = 20)
    : IRequest<Result<PagedResult<AdminVehicleDto>>>;

public sealed class ListComplexVehiclesHandler(IResidentialRepository repo, IVehicleRepository vehicles, ICurrentUser user)
    : IRequestHandler<ListComplexVehiclesQuery, Result<PagedResult<AdminVehicleDto>>>
{
    public async Task<Result<PagedResult<AdminVehicleDto>>> Handle(ListComplexVehiclesQuery request, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<PagedResult<AdminVehicleDto>>(access.Error!);
        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var rows = await vehicles.ListAsync(request.ComplexId, request.View, request.TowerId, request.Since, page, size, ct);
        return Result.Success(new PagedResult<AdminVehicleDto>(rows.Items.Select(r => r.ToAdminDto()).ToList(), rows.Page, rows.PageSize, rows.TotalCount));
    }
}

/// <summary>Contador «Vehículos por aprobar» del inicio (CU-1.03.06-06).</summary>
public sealed record GetVehicleSummaryQuery(Guid ComplexId) : IRequest<Result<VehicleSummaryDto>>;

public sealed class GetVehicleSummaryHandler(IResidentialRepository repo, IVehicleRepository vehicles, ICurrentUser user)
    : IRequestHandler<GetVehicleSummaryQuery, Result<VehicleSummaryDto>>
{
    public async Task<Result<VehicleSummaryDto>> Handle(GetVehicleSummaryQuery request, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<VehicleSummaryDto>(access.Error!);
        return Result.Success(new VehicleSummaryDto(await vehicles.CountPendingAsync(request.ComplexId, ct)));
    }
}

public sealed record GetComplexVehicleQuery(Guid ComplexId, Guid VehicleId) : IRequest<Result<AdminVehicleDetailDto>>;

public sealed class GetComplexVehicleHandler(IResidentialRepository repo, IVehicleRepository vehicles, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetComplexVehicleQuery, Result<AdminVehicleDetailDto>>
{
    public async Task<Result<AdminVehicleDetailDto>> Handle(GetComplexVehicleQuery request, CancellationToken ct)
    {
        var (vehicle, error) = await ComplexVehicle.LoadAsync(repo, vehicles, user, request.ComplexId, request.VehicleId, ct);
        if (error is not null) return Result.Failure<AdminVehicleDetailDto>(error);
        return Result.Success(await VehicleDetail.BuildAsync(repo, vehicles, vehicle!, clock.GetUtcNow(), ct));
    }
}

internal static class VehicleDetail
{
    /// <summary>«Deshacer» dura un minuto, como en los comprobantes (*Supuesto*).</summary>
    public static readonly TimeSpan UndoWindow = TimeSpan.FromMinutes(1);

    public static async Task<AdminVehicleDetailDto> BuildAsync(
        IResidentialRepository repo, IVehicleRepository vehicles, Vehicle vehicle, DateTimeOffset now, CancellationToken ct)
    {
        var row = (await vehicles.GetRowAsync(vehicle.Id, ct))!;
        var unit = await repo.GetUnitAsync(vehicle.UnitId, ct);
        OtherUnitPlateDto? other = null;
        if (vehicle.Alerts.Contains(VehicleAlert.PlateInOtherUnit))
        {
            var match = (await vehicles.GetActiveForComplexAsync(vehicle.ComplexId, ct))
                .Where(x => x.Plate == vehicle.Plate && x.UnitId != vehicle.UnitId)
                .OrderByDescending(x => x.Status == VehicleStatus.Approved)
                .FirstOrDefault();
            if (match is not null && await vehicles.GetRowAsync(match.Id, ct) is { } m) other = new(match.Id, m.TowerName, m.Number);
        }
        var canUndo = vehicle.Status is VehicleStatus.Approved or VehicleStatus.Rejected && vehicle.ReviewedAt is { } at && now - at <= UndoWindow;
        return new AdminVehicleDetailDto(
            row.ToAdminDto(), unit?.ParkingSlots ?? [], other, vehicle.CardKey is not null, vehicle.DeactivatedAt, vehicle.DeactivatedBy, canUndo,
            vehicle.Status == VehicleStatus.PendingApproval ? vehicle.CorrectedAt : null, vehicle.Status == VehicleStatus.PendingApproval ? vehicle.CorrectedReason : null);
    }
}

/// <summary>La foto de la tarjeta: solo la administradora del conjunto (T-1.03.01). Portería y residentes nunca.</summary>
public sealed record GetVehicleCardQuery(Guid ComplexId, Guid VehicleId) : IRequest<Result<ReceiptFile>>;

public sealed class GetVehicleCardHandler(IResidentialRepository repo, IVehicleRepository vehicles, IStorageService storage, ICurrentUser user)
    : IRequestHandler<GetVehicleCardQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(GetVehicleCardQuery request, CancellationToken ct)
    {
        var (vehicle, error) = await ComplexVehicle.LoadAsync(repo, vehicles, user, request.ComplexId, request.VehicleId, ct);
        if (error is not null) return Result.Failure<ReceiptFile>(error);
        var stream = vehicle!.CardKey is null ? null : await storage.OpenAsync(vehicle.CardKey, ct);
        if (stream is null) return Result.Failure<ReceiptFile>(VehicleReviewErrors.NoCard);
        return Result.Success(new ReceiptFile(stream, vehicle.CardContentType ?? "application/octet-stream", vehicle.CardFileName ?? "tarjeta"));
    }
}

public enum VehicleDecision
{
    Approve,
    Reject,
    Undo,
    Deactivate,
}

/// <summary>
/// CU-1.03.07 y .09: aprobar, rechazar con motivo, deshacer (un minuto) o dar de baja lo aprobado.
/// Solo la administradora decide, a mano; las alertas no bloquean. El aviso al residente es *Dato pendiente* (log).
/// </summary>
public sealed record ReviewVehicleCommand(Guid ComplexId, Guid VehicleId, VehicleDecision Decision, string? Reason = null)
    : IRequest<Result<AdminVehicleDetailDto>>;

public sealed class ReviewVehicleValidator : AbstractValidator<ReviewVehicleCommand>
{
    public ReviewVehicleValidator()
    {
        When(x => x.Decision == VehicleDecision.Reject, () =>
            RuleFor(x => x.Reason).NotEmpty().WithMessage("Elige el motivo")
                .MaximumLength(160).WithMessage("El motivo puede tener hasta 160 caracteres"));
    }
}

public sealed class ReviewVehicleHandler(
    IResidentialRepository repo, IVehicleRepository vehicles, ICurrentUser user, TimeProvider clock, ILogger<ReviewVehicleHandler> log)
    : IRequestHandler<ReviewVehicleCommand, Result<AdminVehicleDetailDto>>
{
    public async Task<Result<AdminVehicleDetailDto>> Handle(ReviewVehicleCommand request, CancellationToken ct)
    {
        var (vehicle, error) = await ComplexVehicle.LoadAsync(repo, vehicles, user, request.ComplexId, request.VehicleId, ct);
        if (error is not null) return Result.Failure<AdminVehicleDetailDto>(error);
        var v = vehicle!;
        var now = clock.GetUtcNow();
        switch (request.Decision)
        {
            case VehicleDecision.Approve or VehicleDecision.Reject:
                if (v.Status != VehicleStatus.PendingApproval) return Result.Failure<AdminVehicleDetailDto>(VehicleReviewErrors.NotPending);
                v.Status = request.Decision == VehicleDecision.Approve ? VehicleStatus.Approved : VehicleStatus.Rejected;
                v.RejectionReason = request.Decision == VehicleDecision.Reject ? request.Reason!.Trim() : null;
                v.ReviewedAt = now;
                break;
            case VehicleDecision.Undo:
                if (v.Status is not (VehicleStatus.Approved or VehicleStatus.Rejected) || v.ReviewedAt is not { } at || now - at > VehicleDetail.UndoWindow)
                    return Result.Failure<AdminVehicleDetailDto>(VehicleReviewErrors.CannotUndo);
                v.Status = VehicleStatus.PendingApproval;
                v.RejectionReason = null;
                v.ReviewedAt = null;
                break;
            case VehicleDecision.Deactivate:
                if (v.Status != VehicleStatus.Approved) return Result.Failure<AdminVehicleDetailDto>(VehicleReviewErrors.NotApproved);
                v.Status = VehicleStatus.Deactivated;
                v.DeactivatedAt = now;
                v.DeactivatedBy = DeactivatedBy.Admin;
                v.AuthorizedPlate = null;
                // La foto de la tarjeta se conserva: la política de retención está bloqueada (T-1.03.01, CU-1.03.09-03).
                break;
        }
        v.UpdatedAt = now;
        v.UpdatedBy = user.UserId;
        await vehicles.SaveChangesAsync(ct);
        log.LogInformation("Vehículo {Vehicle}: {Decision}; aviso al residente pendiente", v.Id, request.Decision);
        return Result.Success(await VehicleDetail.BuildAsync(repo, vehicles, v, now, ct));
    }
}

/// <summary>
/// CU-1.03.08: aprueba en lote solo los que siguen por aprobar y sin alertas; responde por vehículo.
/// Repetir el mismo lote no cambia nada otra vez: lo ya aprobado se informa como aprobado sin volver a avisar.
/// </summary>
public sealed record ApproveVehicleBatchCommand(Guid ComplexId, IReadOnlyList<Guid> Ids) : IRequest<Result<BatchApproveResultDto>>;

public sealed class ApproveVehicleBatchValidator : AbstractValidator<ApproveVehicleBatchCommand>
{
    public ApproveVehicleBatchValidator()
    {
        RuleFor(x => x.Ids).NotEmpty().WithMessage("Elige al menos un vehículo")
            .Must(ids => ids.Count <= 100).WithMessage("Se aprueban hasta 100 vehículos a la vez");
    }
}

public sealed class ApproveVehicleBatchHandler(
    IResidentialRepository repo, IVehicleRepository vehicles, ICurrentUser user, TimeProvider clock, ILogger<ApproveVehicleBatchHandler> log)
    : IRequestHandler<ApproveVehicleBatchCommand, Result<BatchApproveResultDto>>
{
    public async Task<Result<BatchApproveResultDto>> Handle(ApproveVehicleBatchCommand request, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<BatchApproveResultDto>(access.Error!);
        var found = (await vehicles.GetManyAsync(request.ComplexId, request.Ids.Distinct(), ct)).ToDictionary(v => v.Id);
        var now = clock.GetUtcNow();
        var approved = new List<Guid>();
        var failed = new List<BatchFailureDto>();
        foreach (var id in request.Ids.Distinct())
        {
            if (!found.TryGetValue(id, out var v)) failed.Add(new(id, "No encontramos ese vehículo."));
            else if (v.Status == VehicleStatus.Approved) approved.Add(id);
            else if (v.Status != VehicleStatus.PendingApproval) failed.Add(new(id, "Ese vehículo ya no está por aprobar."));
            else if (v.Alerts.Count > 0) failed.Add(new(id, "Tiene alertas: se revisa uno por uno."));
            else
            {
                v.Status = VehicleStatus.Approved;
                v.ReviewedAt = now;
                v.UpdatedAt = now;
                v.UpdatedBy = user.UserId;
                approved.Add(id);
                log.LogInformation("Vehículo {Vehicle} aprobado en lote; aviso al residente pendiente", id);
            }
        }
        await vehicles.SaveChangesAsync(ct);
        return Result.Success(new BatchApproveResultDto(approved, failed));
    }
}
