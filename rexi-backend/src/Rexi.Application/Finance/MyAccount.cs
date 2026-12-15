using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Residential;

namespace Rexi.Application.Finance;

/// <summary>Estado de la cuenta del residente. «En validación» llega con los comprobantes (CU-1.02.07).</summary>
public enum AccountStatus
{
    Paid,
    Pending,
    Overdue,
}

/// <summary>Cuota en Mi cuenta. <c>Pending</c> es lo que falta pagar; sin pagos registrados todavía, es el total.</summary>
public sealed record AccountFeeDto(
    Guid Id, string Period, DateOnly DueDate,
    decimal Base, decimal Parking, decimal Storage, decimal Extraordinary, decimal LateInterest, decimal CreditApplied,
    decimal Total, decimal Pending, bool Overdue);

/// <summary>C2 Mi cuenta (CU-1.02.06). Solo cuotas enviadas: los borradores no los ve el residente.</summary>
public sealed record AccountDto(
    Guid UnitId, string TowerName, string Number, ResidentRelation Relation,
    AccountStatus Status, decimal BalanceDue, int OverdueCount, IReadOnlyList<AccountFeeDto> Fees);

public static class AccountErrors
{
    public static readonly Error NoUnit = new(ErrorKind.NotFound, "Aún no tienes una unidad vinculada.");
}

/// <summary>Mi cuenta del residente que pregunta (propietario o arrendatario).</summary>
public sealed record GetMyAccountQuery : IRequest<Result<AccountDto>>;

public sealed class GetMyAccountHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyAccountQuery, Result<AccountDto>>
{
    /// <summary>Las fechas límite son días de Colombia (UTC−5, sin horario de verano).</summary>
    private static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);

    public async Task<Result<AccountDto>> Handle(GetMyAccountQuery request, CancellationToken ct)
    {
        if (user.UserId is not { } userId) return Result.Failure<AccountDto>(AccountErrors.NoUnit);
        var home = await repo.GetResidencyAsync(userId, ct);
        if (home is null) return Result.Failure<AccountDto>(AccountErrors.NoUnit);

        var today = DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(Colombia).DateTime);
        // *Dato pendiente:* los pagos (CU-1.02.07 a .09) aún no existen; lo pendiente es el total de cada cuota.
        var fees = (await finance.GetSentFeesForUnitAsync(home.UnitId, ct))
            .Select(f => new AccountFeeDto(
                f.Id, f.Period, f.DueDate, f.BaseAmount, f.ParkingAmount, f.StorageAmount, f.ExtraordinaryAmount, f.LateInterest, f.CreditApplied,
                f.Total, f.Total, f.Total > 0 && f.DueDate < today))
            .ToList();
        var balance = fees.Sum(f => f.Pending);
        var overdue = fees.Count(f => f.Overdue);
        var status = overdue > 0 ? AccountStatus.Overdue : balance > 0 ? AccountStatus.Pending : AccountStatus.Paid;
        return Result.Success(new AccountDto(home.UnitId, home.TowerName, home.Number, home.Relation, status, balance, overdue, fees));
    }
}
