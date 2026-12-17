using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Gate;
using Rexi.Application.Parcels;
using Rexi.Application.Residential;
using Rexi.Domain.Pqrs;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Reports;

/// <summary>Recaudo de un mes (AAAA-MM).</summary>
public sealed record MonthCollectionDto(string Month, decimal Billed, decimal Collected);

/// <summary>
/// Panel de inicio de la administradora (aprobado por el CEO, 2026-12-11): lo que pasó con la plata, lo que está por
/// atender y lo que pasa hoy en portería. Comprobantes, vehículos y reservas por aprobar tienen su propio endpoint.
/// <c>Collection</c> trae el mes actual y los dos anteriores, del más antiguo al actual; con <c>Portfolio</c>, es
/// <c>null</c> mientras el conjunto no tenga cuotas enviadas («Aún no hay cuotas»). Solo cifras agregadas.
/// </summary>
public sealed record DashboardDto(
    string Month, IReadOnlyList<MonthCollectionDto>? Collection, PortfolioDto? Portfolio,
    int PqrsUnanswered, int PqrsOverdue, int VisitorsInside, int VisitsOverdue, int ParcelsPending, int ParcelsUncollected);

public sealed record GetDashboardQuery(Guid ComplexId) : IRequest<Result<DashboardDto>>;

public sealed class GetDashboardHandler(
    IResidentialRepository repo, IAssemblyReportSource source, IGateRepository gate, IParcelRepository parcels, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetDashboardQuery, Result<DashboardDto>>
{
    public async Task<Result<DashboardDto>> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<DashboardDto>(loaded.Error!);
        var complexId = request.ComplexId;
        var now = clock.GetUtcNow();
        var today = PqrsRules.Day(now);

        // Recaudo y cartera con las mismas cuentas del informe de asamblea.
        var fees = await source.SentFeesAsync(complexId, ct);
        var payments = await source.PaymentsAsync(complexId, ct);
        var collection = fees.Count == 0
            ? null
            : new[] { -2, -1, 0 }.Select(i => ReportPeriod.Month(today.AddMonths(i))).Select(m =>
            {
                var c = AssemblyReportBuilder.Collection(fees, payments, m, m);
                return new MonthCollectionDto(m, c.Billed, c.Collected);
            }).ToList();
        var portfolio = await AssemblyReportBuilder.PortfolioAsync(repo, complexId, fees, payments, today, ct);

        // PQRS sin responder (de cualquier mes) y las que ya pasaron el plazo.
        var pending = (await source.PqrsAsync(complexId, ct)).Where(p => p.Pending).ToList();
        var overdue = pending.Count(p => PqrsRules.Deadline(p, now).State == PqrsDeadlineState.Overdue);

        // Portería: visitantes adentro y los que siguen adentro con el horario vencido.
        var (inside, _) = await gate.CountInsideAsync(complexId, ct);
        var visitsOverdue = (await gate.VisitsInsideAsync(complexId, ct)).Count(v => VisitRules.StatusAt(v, now) == VisitStatus.Expired);

        // Encomiendas por entregar; «sin recoger» desde el recordatorio de los 3 días (CU-1.07.07).
        var toDeliver = await parcels.PendingAsync(complexId, ct);
        var uncollected = toDeliver.Count(p => now - p.ArrivedAt > SendParcelRemindersHandler.After);

        return Result.Success(new DashboardDto(
            ReportPeriod.Month(today), collection, portfolio, pending.Count, overdue, inside, visitsOverdue, toDeliver.Count, uncollected));
    }
}
