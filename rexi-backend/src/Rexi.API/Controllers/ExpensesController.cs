using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Expenses;
using Rexi.Domain.Expenses;

namespace Rexi.API.Controllers;

/// <summary>Gastos del conjunto (openspec/changes/control-de-gastos; *Supuesto* hasta que el CEO apruebe el alcance).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/expenses")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ExpensesController(ISender sender) : ControllerBase
{
    public sealed record VoidRequest(string? Reason);

    /// <summary>Página de gastos de más reciente a más antigua, con el total de los activos del filtro. <c>month</c> como AAAA-MM.</summary>
    [HttpGet]
    [ProducesResponseType<ExpenseListDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExpenseListDto>> List(
        Guid complexId, [FromQuery] string? month = null, [FromQuery] Guid? categoryId = null, [FromQuery] ExpenseStatus? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Reply(await sender.Send(new ListExpensesQuery(complexId, month, categoryId, status, page, pageSize), ct));

    [HttpGet("{id:guid}", Name = "GetExpense")]
    [ProducesResponseType<ExpenseDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExpenseDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new GetExpenseQuery(complexId, id), ct));

    /// <summary>Multipart con <c>categoryId</c>, <c>description</c>, <c>supplier</c>, <c>date</c>, <c>amount</c> y <c>support</c> opcional (PDF, JPG o PNG, 10 MB).</summary>
    [HttpPost]
    [RequestSizeLimit(FineFiles.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineFiles.MaxBytes + 64 * 1024)]
    [ProducesResponseType<ExpenseDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ExpenseDetailDto>> Create(
        Guid complexId, IFormFile? support, [FromForm] Guid? categoryId, [FromForm] string? description, [FromForm] string? supplier,
        [FromForm] DateOnly? date, [FromForm] decimal? amount, CancellationToken ct)
    {
        if (FineFiles.Check(support, support: true, out var ext) is { } bad) return this.ToProblem(bad);
        await using var stream = support is { Length: > 0 } ? support.OpenReadStream() : null;
        var result = await sender.Send(new SaveExpenseCommand(complexId, null, categoryId, description, supplier, date, amount, stream, ext), ct);
        return result.IsSuccess ? CreatedAtRoute("GetExpense", new { complexId, id = result.Value!.Expense.Id }, result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Corrige el gasto: lo mismo que al registrar; el soporte, si llega, reemplaza al anterior. Queda en el historial.</summary>
    [HttpPut("{id:guid}")]
    [RequestSizeLimit(FineFiles.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineFiles.MaxBytes + 64 * 1024)]
    [ProducesResponseType<ExpenseDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ExpenseDetailDto>> Update(
        Guid complexId, Guid id, IFormFile? support, [FromForm] Guid? categoryId, [FromForm] string? description, [FromForm] string? supplier,
        [FromForm] DateOnly? date, [FromForm] decimal? amount, CancellationToken ct)
    {
        if (FineFiles.Check(support, support: true, out var ext) is { } bad) return this.ToProblem(bad);
        await using var stream = support is { Length: > 0 } ? support.OpenReadStream() : null;
        return Reply(await sender.Send(new SaveExpenseCommand(complexId, id, categoryId, description, supplier, date, amount, stream, ext), ct));
    }

    /// <summary>Anula con motivo: no se borra, queda en el historial y deja de sumar.</summary>
    [HttpPost("{id:guid}/void")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Void(Guid complexId, Guid id, VoidRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new VoidExpenseCommand(complexId, id, body.Reason), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Deshace la anulación en el primer minuto: vuelve a sumar.</summary>
    [HttpPost("{id:guid}/undo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Undo(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new UndoVoidExpenseCommand(complexId, id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    [HttpGet("{id:guid}/support")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Support(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetExpenseSupportQuery(complexId, id), ct);
        return result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>Categorías de gasto del conjunto; la primera vez se crea el catálogo inicial.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/expense-categories")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ExpenseCategoriesController(ISender sender) : ControllerBase
{
    public sealed record CategoryRequest(string? Name);

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ExpenseCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExpenseCategoryDto>>> List(Guid complexId, CancellationToken ct)
    {
        var result = await sender.Send(new ListExpenseCategoriesQuery(complexId), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost]
    [ProducesResponseType<ExpenseCategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ExpenseCategoryDto>> Create(Guid complexId, CategoryRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new CreateExpenseCategoryCommand(complexId, body.Name), ct);
        return result.IsSuccess ? Created($"api/v1/complexes/{complexId}/expense-categories/{result.Value!.Id}", result.Value) : this.ToProblem(result.Error!);
    }
}

/// <summary>Presupuesto anual por categoría con lo ejecutado, y el fondo de reserva.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/budget")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class BudgetController(ISender sender) : ControllerBase
{
    public sealed record SaveRequest(IReadOnlyList<BudgetLineInput>? Lines);

    public sealed record ReserveRequest(string? Kind, decimal? Value);

    [HttpGet]
    [ProducesResponseType<BudgetDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BudgetDto>> Get(Guid complexId, [FromQuery] int? year, CancellationToken ct)
    {
        var result = await sender.Send(new GetBudgetQuery(complexId, year), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Reemplaza el presupuesto del año: las categorías que no vienen quedan sin presupuesto.</summary>
    [HttpPut("{year:int}")]
    [ProducesResponseType<BudgetDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<BudgetDto>> Save(Guid complexId, int year, SaveRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new SaveBudgetCommand(complexId, year, body.Lines), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>El fondo configurado, o <c>204</c> si no hay.</summary>
    [HttpGet("reserve-fund")]
    [ProducesResponseType<ReserveFundSettingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GetReserve(Guid complexId, CancellationToken ct)
    {
        var result = await sender.Send(new GetReserveFundQuery(complexId), ct);
        if (result.IsFailure) return this.ToProblem(result.Error!);
        return result.Value is null ? NoContent() : Ok(result.Value);
    }

    /// <summary><c>kind</c>: <c>percent</c> (sobre lo recaudado), <c>fixed</c> (valor mensual) o <c>none</c> para quitarlo.</summary>
    [HttpPut("reserve-fund")]
    [ProducesResponseType<ReserveFundSettingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SaveReserve(Guid complexId, ReserveRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new SaveReserveFundCommand(complexId, body.Kind, body.Value), ct);
        if (result.IsFailure) return this.ToProblem(result.Error!);
        return result.Value is null ? NoContent() : Ok(result.Value);
    }
}

/// <summary>Reporte de gastos por rango de meses, contra el recaudo, con el fondo de reserva.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/reports/expenses")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ExpenseReportsController(ISender sender) : ControllerBase
{
    /// <summary>Periodo como AAAA-MM: <c>?from=2026-01&amp;to=2026-12</c>. Cada mes del rango sale, aunque tenga $0.</summary>
    [HttpGet]
    [ProducesResponseType<ExpenseReportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ExpenseReportDto>> Get(Guid complexId, [FromQuery] string? from, [FromQuery] string? to, CancellationToken ct)
    {
        var result = await sender.Send(new GetExpenseReportQuery(complexId, from, to), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}
