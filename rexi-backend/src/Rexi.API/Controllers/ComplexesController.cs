using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Residential.Commands;
using Rexi.Application.Residential.Dtos;
using Rexi.Application.Residential.Queries;
using Rexi.Domain.Residential;

namespace Rexi.API.Controllers;

/// <summary>
/// Estructura del conjunto (E01): mis conjuntos, datos del conjunto, torres y unidades.
/// Solo la administradora del conjunto o la plataforma; un conjunto ajeno responde 404.
/// </summary>
[ApiController]
[Route("api/v1/complexes")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexesController(ISender sender) : ControllerBase
{
    public sealed record ComplexRequest(
        string Name, string Nit, string Address, string City, FeeMethod FeeMethod,
        decimal? AnnualBudget, decimal? FixedMonthlyFee, int PaymentDeadlineDay = Complex.DefaultPaymentDeadlineDay);

    public sealed record CreateUnitRequest(
        Guid? TowerId, string? NewTowerName, string Number, int? Floor, decimal? AreaSqm, decimal? Coefficient,
        decimal ParkingCoefficient = 0, decimal StorageCoefficient = 0, int AssignedParking = 0,
        IReadOnlyList<string>? ParkingSlots = null, string? Storage = null, bool ConfirmUnbalanced = false);

    /// <summary>A0 Mis conjuntos (CU-1.01.01).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ComplexListItemDto>>> List(CancellationToken ct) =>
        Reply(await sender.Send(new ListMyComplexesQuery(), ct));

    /// <summary>Crear un conjunto (CU-1.01.02).</summary>
    [HttpPost]
    public async Task<ActionResult<ComplexDto>> Create(ComplexRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new CreateComplexCommand(
            body.Name, body.Nit, body.Address, body.City, body.FeeMethod, body.AnnualBudget, body.FixedMonthlyFee, body.PaymentDeadlineDay), ct);
        return result.IsSuccess ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value) : this.ToProblem(result.Error!);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ComplexDto>> Get(Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new GetComplexQuery(id), ct));

    /// <summary>Editar los datos del conjunto (CU-1.01.02).</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ComplexDto>> Update(Guid id, ComplexRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new UpdateComplexCommand(
            id, body.Name, body.Nit, body.Address, body.City, body.FeeMethod, body.AnnualBudget, body.FixedMonthlyFee, body.PaymentDeadlineDay), ct));

    /// <summary>A2 Estructura: resumen, avisos y unidades de 20 en 20 (CU-1.01.06 y CU-1.01.08).</summary>
    [HttpGet("{id:guid}/structure")]
    public async Task<ActionResult<StructureDto>> Structure(Guid id, [FromQuery] Guid? towerId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Reply(await sender.Send(new GetStructureQuery(id, towerId, page, pageSize), ct));

    /// <summary>
    /// Agregar una unidad a mano (CU-1.01.07). Si la suma de coeficientes no cuadraría, responde 409 con
    /// <c>code: coeficientes-descuadrados</c> y <c>coefficientSum</c>; con <c>confirmUnbalanced: true</c> se guarda igual.
    /// </summary>
    [HttpPost("{id:guid}/units")]
    public async Task<ActionResult<UnitDto>> CreateUnit(Guid id, CreateUnitRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new CreateUnitCommand(
            id, body.TowerId, body.NewTowerName, body.Number, body.Floor, body.AreaSqm, body.Coefficient,
            body.ParkingCoefficient, body.StorageCoefficient, body.AssignedParking, body.ParkingSlots, body.Storage, body.ConfirmUnbalanced), ct);
        return result.IsSuccess ? CreatedAtAction(nameof(UnitsController.Get), "Units", new { id = result.Value!.Id }, result.Value) : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>Una unidad: ver y editar. La torre y el número no cambian.</summary>
[ApiController]
[Route("api/v1/units")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class UnitsController(ISender sender) : ControllerBase
{
    public sealed record UpdateUnitRequest(
        int? Floor, decimal? AreaSqm, decimal? Coefficient, decimal ParkingCoefficient = 0, decimal StorageCoefficient = 0,
        int AssignedParking = 0, IReadOnlyList<string>? ParkingSlots = null, string? Storage = null, bool ConfirmUnbalanced = false);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UnitDto>> Get(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetUnitQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UnitDto>> Update(Guid id, UpdateUnitRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new UpdateUnitCommand(
            id, body.Floor, body.AreaSqm, body.Coefficient, body.ParkingCoefficient, body.StorageCoefficient,
            body.AssignedParking, body.ParkingSlots, body.Storage, body.ConfirmUnbalanced), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}
