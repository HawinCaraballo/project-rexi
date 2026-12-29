using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Residential;
using Rexi.Domain.Expenses;
using Rexi.Domain.Finance;
using Rexi.Domain.Visitors;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Expenses;

// Control de gastos (openspec/changes/control-de-gastos; *Supuesto* hasta que el CEO apruebe el alcance).

internal static class ExpenseView
{
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(Colombia.Local(clock.GetUtcNow()).DateTime);

    public static ValidationException Field(string key, string message) => new(new Dictionary<string, string[]> { [key] = [message] });

    /// <summary>Las categorías del conjunto; si no tiene ninguna, crea el catálogo inicial.</summary>
    public static async Task<IReadOnlyList<ExpenseCategory>> CategoriesAsync(IExpenseRepository repo, Guid complexId, TimeProvider clock, CancellationToken ct)
    {
        var list = await repo.CategoriesAsync(complexId, ct);
        if (list.Count > 0) return list;
        var created = ExpenseCatalog.Defaults.Select(n => new ExpenseCategory { ComplexId = complexId, Name = n, CreatedAt = clock.GetUtcNow() }).ToList();
        foreach (var c in created) repo.Add(c);
        await repo.SaveChangesAsync(ct);
        return created;
    }

    /// <summary>Gasto en una categoría sin presupuesto ese año: se guarda y se marca «Sin presupuesto».</summary>
    public static async Task<HashSet<(int Year, Guid Category)>> BudgetedAsync(IExpenseRepository repo, Guid complexId, IEnumerable<int> years, CancellationToken ct)
    {
        var set = new HashSet<(int, Guid)>();
        foreach (var y in years.Distinct())
            foreach (var l in await repo.BudgetAsync(complexId, y, ct))
                if (l.Amount > 0) set.Add((y, l.CategoryId));
        return set;
    }

    public static ExpenseDto ToDto(Expense x, IReadOnlyDictionary<Guid, string> names, HashSet<(int Year, Guid Category)> budgeted) =>
        new(x.Id, x.CategoryId, names.GetValueOrDefault(x.CategoryId, ""), x.Description, x.Supplier, x.ExpenseDate, x.Amount, x.Status,
            x.SupportKey is not null, x.VoidReason, x.Status == ExpenseStatus.Active && !budgeted.Contains((x.ExpenseDate.Year, x.CategoryId)));

    public static async Task<ExpenseDto> OneAsync(IExpenseRepository repo, Expense x, TimeProvider clock, CancellationToken ct)
    {
        var names = (await CategoriesAsync(repo, x.ComplexId, clock, ct)).ToDictionary(c => c.Id, c => c.Name);
        return ToDto(x, names, await BudgetedAsync(repo, x.ComplexId, [x.ExpenseDate.Year], ct));
    }

    public static async Task<string> ActorAsync(IIdentityService identity, ICurrentUser user, CancellationToken ct) =>
        user.UserId is { } id ? (await identity.FindByIdAsync(id, ct))?.FullName ?? "" : "";
}

// ───────────── Categorías ─────────────

public sealed record ListExpenseCategoriesQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<ExpenseCategoryDto>>>;

public sealed class ListExpenseCategoriesHandler(IExpenseRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ListExpenseCategoriesQuery, Result<IReadOnlyList<ExpenseCategoryDto>>>
{
    public async Task<Result<IReadOnlyList<ExpenseCategoryDto>>> Handle(ListExpenseCategoriesQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IReadOnlyList<ExpenseCategoryDto>>(access.Error!);
        IReadOnlyList<ExpenseCategoryDto> list = (await ExpenseView.CategoriesAsync(repo, r.ComplexId, clock, ct)).OrderBy(c => c.Name).Select(c => new ExpenseCategoryDto(c.Id, c.Name)).ToList();
        return Result.Success(list);
    }
}

public sealed record CreateExpenseCategoryCommand(Guid ComplexId, string? Name) : IRequest<Result<ExpenseCategoryDto>>;

public sealed class CreateExpenseCategoryValidator : AbstractValidator<CreateExpenseCategoryCommand>
{
    public CreateExpenseCategoryValidator() =>
        RuleFor(x => x.Name).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Escribe el nombre")
            .MaximumLength(60).WithMessage("Usa máximo 60 caracteres").OverridePropertyName("name");
}

public sealed class CreateExpenseCategoryHandler(IExpenseRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CreateExpenseCategoryCommand, Result<ExpenseCategoryDto>>
{
    public async Task<Result<ExpenseCategoryDto>> Handle(CreateExpenseCategoryCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ExpenseCategoryDto>(access.Error!);
        var name = r.Name!.Trim();
        var all = await ExpenseView.CategoriesAsync(repo, r.ComplexId, clock, ct);
        if (all.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase))) throw ExpenseView.Field("name", "Esa categoría ya existe");
        var category = new ExpenseCategory { ComplexId = r.ComplexId, Name = name, CreatedAt = clock.GetUtcNow() };
        repo.Add(category);
        await repo.SaveChangesAsync(ct);
        return Result.Success(new ExpenseCategoryDto(category.Id, category.Name));
    }
}

// ───────────── Gastos ─────────────

/// <summary>Registrar (sin <c>Id</c>) o corregir un gasto. El soporte (PDF, JPG o PNG) es opcional; al editar, si llega, reemplaza al anterior.</summary>
public sealed record SaveExpenseCommand(
    Guid ComplexId, Guid? Id, Guid? CategoryId, string? Description, string? Supplier, DateOnly? Date, decimal? Amount, Stream? Support, string? SupportExtension)
    : IRequest<Result<ExpenseDetailDto>>;

public sealed class SaveExpenseValidator : AbstractValidator<SaveExpenseCommand>
{
    public SaveExpenseValidator()
    {
        RuleFor(x => x.CategoryId).NotNull().WithMessage("Elige la categoría").OverridePropertyName("categoryId");
        RuleFor(x => x.Description).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Describe el gasto").OverridePropertyName("description");
        RuleFor(x => x.Description).MaximumLength(200).WithMessage("Usa máximo 200 caracteres").OverridePropertyName("description");
        RuleFor(x => x.Supplier).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el proveedor").OverridePropertyName("supplier");
        RuleFor(x => x.Supplier).MaximumLength(120).WithMessage("Usa máximo 120 caracteres").OverridePropertyName("supplier");
        RuleFor(x => x.Date).NotNull().WithMessage("Elige la fecha").OverridePropertyName("date");
        RuleFor(x => x.Amount).Must(a => a is > 0 and <= 100_000_000_000m).WithMessage("Escribe un valor mayor que cero").OverridePropertyName("amount");
    }
}

public sealed class SaveExpenseHandler(
    IExpenseRepository repo, IResidentialRepository complexes, IIdentityService identity, IStorageService storage, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<SaveExpenseCommand, Result<ExpenseDetailDto>>
{
    public async Task<Result<ExpenseDetailDto>> Handle(SaveExpenseCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ExpenseDetailDto>(access.Error!);
        if (r.Date!.Value > ExpenseView.Today(clock)) throw ExpenseView.Field("date", ExpenseErrors.FutureDate);
        var categories = (await ExpenseView.CategoriesAsync(repo, r.ComplexId, clock, ct)).ToDictionary(c => c.Id, c => c.Name);
        if (!categories.ContainsKey(r.CategoryId!.Value)) throw ExpenseView.Field("categoryId", "Elige la categoría");

        var now = clock.GetUtcNow();
        var by = await ExpenseView.ActorAsync(identity, user, ct);
        var description = r.Description!.Trim();
        var supplier = r.Supplier!.Trim();
        var support = r.Support is null ? null : await storage.SaveAsync(r.Support, "gastos", r.SupportExtension ?? "", ct);
        Expense expense;
        if (r.Id is { } id)
        {
            var found = await repo.GetAsync(id, ct);
            if (found is null || found.ComplexId != r.ComplexId) return Result.Failure<ExpenseDetailDto>(ExpenseErrors.NotFound);
            if (found.Status != ExpenseStatus.Active) return Result.Failure<ExpenseDetailDto>(ExpenseErrors.NotActive);
            expense = found;
            if (expense.Edit(r.CategoryId.Value, description, supplier, r.Date.Value, r.Amount!.Value, support, by, now) is { } e) repo.Add(e);
        }
        else
        {
            expense = new Expense
            {
                ComplexId = r.ComplexId, CategoryId = r.CategoryId.Value, Description = description, Supplier = supplier,
                ExpenseDate = r.Date.Value, Amount = r.Amount!.Value, SupportKey = support, CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId,
            };
            repo.Add(expense);
            repo.Add(expense.Created(by, now));
        }
        await repo.SaveChangesAsync(ct);
        return Result.Success(await ExpenseDetail.BuildAsync(repo, expense, clock, ct));
    }
}

internal static class ExpenseDetail
{
    public static async Task<ExpenseDetailDto> BuildAsync(IExpenseRepository repo, Expense x, TimeProvider clock, CancellationToken ct)
    {
        var loaded = await repo.GetAsync(x.Id, ct) ?? x;
        return new ExpenseDetailDto(
            await ExpenseView.OneAsync(repo, loaded, clock, ct),
            loaded.Events.OrderBy(e => e.At).Select(e => new ExpenseEventDto(e.At, e.Kind, e.By, e.Detail)).ToList());
    }
}

public sealed record GetExpenseQuery(Guid ComplexId, Guid Id) : IRequest<Result<ExpenseDetailDto>>;

public sealed class GetExpenseHandler(IExpenseRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetExpenseQuery, Result<ExpenseDetailDto>>
{
    public async Task<Result<ExpenseDetailDto>> Handle(GetExpenseQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ExpenseDetailDto>(access.Error!);
        var x = await repo.GetAsync(r.Id, ct);
        return x is null || x.ComplexId != r.ComplexId ? Result.Failure<ExpenseDetailDto>(ExpenseErrors.NotFound) : Result.Success(await ExpenseDetail.BuildAsync(repo, x, clock, ct));
    }
}

public sealed record ListExpensesQuery(Guid ComplexId, string? Month, Guid? CategoryId, ExpenseStatus? Status, int Page, int PageSize) : IRequest<Result<ExpenseListDto>>;

public sealed class ListExpensesValidator : AbstractValidator<ListExpensesQuery>
{
    public ListExpensesValidator()
    {
        RuleFor(x => x.Month).Must(m => m is null || FeePeriod.TryParse(m, out _)).WithMessage("Elige el mes").OverridePropertyName("month");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o más").OverridePropertyName("page");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("Pide entre 1 y 100 por página").OverridePropertyName("pageSize");
    }
}

public sealed class ListExpensesHandler(IExpenseRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ListExpensesQuery, Result<ExpenseListDto>>
{
    public async Task<Result<ExpenseListDto>> Handle(ListExpensesQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ExpenseListDto>(access.Error!);
        var names = (await ExpenseView.CategoriesAsync(repo, r.ComplexId, clock, ct)).ToDictionary(c => c.Id, c => c.Name);
        var (rows, total, sum) = await repo.ListAsync(r.ComplexId, r.Month, r.CategoryId, r.Status, r.Page, r.PageSize, ct);
        var budgeted = await ExpenseView.BudgetedAsync(repo, r.ComplexId, rows.Select(x => x.ExpenseDate.Year), ct);
        return Result.Success(new ExpenseListDto(new PagedResult<ExpenseDto>(rows.Select(x => ExpenseView.ToDto(x, names, budgeted)).ToList(), r.Page, r.PageSize, total), sum));
    }
}

/// <summary>Anular, no borrar: queda en el historial con su motivo y deja de sumar.</summary>
public sealed record VoidExpenseCommand(Guid ComplexId, Guid Id, string? Reason) : IRequest<Result>;

public sealed class VoidExpenseValidator : AbstractValidator<VoidExpenseCommand>
{
    public VoidExpenseValidator() =>
        RuleFor(x => x.Reason).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el motivo")
            .MaximumLength(300).WithMessage("Usa máximo 300 caracteres").OverridePropertyName("reason");
}

public sealed class VoidExpenseHandler(IExpenseRepository repo, IResidentialRepository complexes, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<VoidExpenseCommand, Result>
{
    public async Task<Result> Handle(VoidExpenseCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var x = await repo.GetAsync(r.Id, ct);
        if (x is null || x.ComplexId != r.ComplexId) return Result.Failure(ExpenseErrors.NotFound);
        if (x.Void(r.Reason!, await ExpenseView.ActorAsync(identity, user, ct), clock.GetUtcNow()) is not { } e) return Result.Failure(ExpenseErrors.NotActive);
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>Deshace la anulación, dentro del primer minuto.</summary>
public sealed record UndoVoidExpenseCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class UndoVoidExpenseHandler(IExpenseRepository repo, IResidentialRepository complexes, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UndoVoidExpenseCommand, Result>
{
    public async Task<Result> Handle(UndoVoidExpenseCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var x = await repo.GetAsync(r.Id, ct);
        if (x is null || x.ComplexId != r.ComplexId) return Result.Failure(ExpenseErrors.NotFound);
        if (x.UndoVoid(await ExpenseView.ActorAsync(identity, user, ct), clock.GetUtcNow()) is not { } e) return Result.Failure(ExpenseErrors.CannotUndo);
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed record GetExpenseSupportQuery(Guid ComplexId, Guid Id) : IRequest<Result<ReceiptFile>>;

public sealed class GetExpenseSupportHandler(IExpenseRepository repo, IResidentialRepository complexes, IStorageService storage, ICurrentUser user)
    : IRequestHandler<GetExpenseSupportQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(GetExpenseSupportQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ReceiptFile>(access.Error!);
        var x = await repo.GetAsync(r.Id, ct);
        if (x is null || x.ComplexId != r.ComplexId) return Result.Failure<ReceiptFile>(ExpenseErrors.NotFound);
        if (x.SupportKey is null) return Result.Failure<ReceiptFile>(ExpenseErrors.SupportMissing);
        var stream = await storage.OpenAsync(x.SupportKey, ct);
        return stream is null
            ? Result.Failure<ReceiptFile>(ExpenseErrors.SupportMissing)
            : Result.Success(new ReceiptFile(stream, Path.GetExtension(x.SupportKey).ToLowerInvariant() switch { ".pdf" => "application/pdf", ".png" => "image/png", _ => "image/jpeg" }, Path.GetFileName(x.SupportKey)));
    }
}

// ───────────── Presupuesto ─────────────

internal static class BudgetBuilder
{
    public static BudgetDto Build(int year, IReadOnlyList<ExpenseCategory> categories, IReadOnlyList<BudgetLine> lines, IReadOnlyList<ExpenseFact> facts)
    {
        var budget = lines.ToDictionary(l => l.CategoryId, l => l.Amount);
        var spent = facts.GroupBy(f => f.CategoryId).ToDictionary(g => g.Key, g => g.Sum(f => f.Amount));
        var rows = categories.OrderBy(c => c.Name).Select(c =>
        {
            var b = budget.GetValueOrDefault(c.Id);
            var e = spent.GetValueOrDefault(c.Id);
            return new BudgetRowDto(c.Id, c.Name, b, e, b - e, b > 0 ? (int)Math.Round(e / b * 100, MidpointRounding.AwayFromZero) : null, b == 0 && e > 0);
        }).ToList();
        return new BudgetDto(year, rows, rows.Sum(x => x.Budgeted), rows.Sum(x => x.Executed));
    }
}

public sealed record GetBudgetQuery(Guid ComplexId, int? Year) : IRequest<Result<BudgetDto>>;

public sealed class GetBudgetHandler(IExpenseRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetBudgetQuery, Result<BudgetDto>>
{
    public async Task<Result<BudgetDto>> Handle(GetBudgetQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<BudgetDto>(access.Error!);
        var year = r.Year ?? ExpenseView.Today(clock).Year;
        var categories = await ExpenseView.CategoriesAsync(repo, r.ComplexId, clock, ct);
        return Result.Success(BudgetBuilder.Build(
            year, categories, await repo.BudgetAsync(r.ComplexId, year, ct), await repo.FactsAsync(r.ComplexId, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31), ct)));
    }
}

/// <summary>Reemplaza el presupuesto del año: las categorías que no vienen quedan sin presupuesto.</summary>
public sealed record SaveBudgetCommand(Guid ComplexId, int Year, IReadOnlyList<BudgetLineInput>? Lines) : IRequest<Result<BudgetDto>>;

public sealed class SaveBudgetValidator : AbstractValidator<SaveBudgetCommand>
{
    public SaveBudgetValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Elige el año").OverridePropertyName("year");
        RuleFor(x => x.Lines).NotNull().WithMessage("Escribe el presupuesto").OverridePropertyName("lines");
        RuleForEach(x => x.Lines).Must(l => l.CategoryId is not null && l.Amount is >= 0 and <= 100_000_000_000m)
            .WithMessage("Revisa el valor: debe ser cero o más").OverridePropertyName("lines");
    }
}

public sealed class SaveBudgetHandler(IExpenseRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<SaveBudgetCommand, Result<BudgetDto>>
{
    public async Task<Result<BudgetDto>> Handle(SaveBudgetCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<BudgetDto>(access.Error!);
        var categories = await ExpenseView.CategoriesAsync(repo, r.ComplexId, clock, ct);
        var known = categories.Select(c => c.Id).ToHashSet();
        if (r.Lines!.Any(l => !known.Contains(l.CategoryId!.Value))) throw ExpenseView.Field("lines", "Una categoría ya no existe. Actualiza la página.");
        var existing = (await repo.BudgetAsync(r.ComplexId, r.Year, ct)).ToDictionary(l => l.CategoryId);
        var wanted = r.Lines!.GroupBy(l => l.CategoryId!.Value).ToDictionary(g => g.Key, g => g.Last().Amount!.Value);
        foreach (var (id, amount) in wanted)
        {
            if (existing.TryGetValue(id, out var line)) line.Amount = amount;
            else repo.Add(new BudgetLine { ComplexId = r.ComplexId, Year = r.Year, CategoryId = id, Amount = amount });
        }
        foreach (var (id, line) in existing)
            if (!wanted.ContainsKey(id)) repo.Remove(line);
        await repo.SaveChangesAsync(ct);
        return Result.Success(BudgetBuilder.Build(
            r.Year, categories, await repo.BudgetAsync(r.ComplexId, r.Year, ct), await repo.FactsAsync(r.ComplexId, new DateOnly(r.Year, 1, 1), new DateOnly(r.Year, 12, 31), ct)));
    }
}

// ───────────── Fondo de reserva ─────────────

public sealed record GetReserveFundQuery(Guid ComplexId) : IRequest<Result<ReserveFundSettingDto?>>;

public sealed class GetReserveFundHandler(IExpenseRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<GetReserveFundQuery, Result<ReserveFundSettingDto?>>
{
    public async Task<Result<ReserveFundSettingDto?>> Handle(GetReserveFundQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ReserveFundSettingDto?>(access.Error!);
        return Result.Success(await repo.ReserveFundAsync(r.ComplexId, ct) is { } s ? new ReserveFundSettingDto(s.Kind.ToString().ToLowerInvariant(), s.Value) : null);
    }
}

/// <summary><c>Kind</c>: <c>percent</c>, <c>fixed</c> o <c>none</c> (quita el fondo).</summary>
public sealed record SaveReserveFundCommand(Guid ComplexId, string? Kind, decimal? Value) : IRequest<Result<ReserveFundSettingDto?>>;

public sealed class SaveReserveFundValidator : AbstractValidator<SaveReserveFundCommand>
{
    public SaveReserveFundValidator()
    {
        RuleFor(x => x.Kind).Must(k => k is "percent" or "fixed" or "none").WithMessage("Elige porcentaje, valor fijo o sin fondo").OverridePropertyName("kind");
        When(x => x.Kind == "percent", () => RuleFor(x => x.Value).Must(v => v is > 0 and <= 100).WithMessage("Escribe un porcentaje entre 0 y 100").OverridePropertyName("value"));
        When(x => x.Kind == "fixed", () => RuleFor(x => x.Value).Must(v => v is > 0 and <= 100_000_000_000m).WithMessage("Escribe un valor mayor que cero").OverridePropertyName("value"));
    }
}

public sealed class SaveReserveFundHandler(IExpenseRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<SaveReserveFundCommand, Result<ReserveFundSettingDto?>>
{
    public async Task<Result<ReserveFundSettingDto?>> Handle(SaveReserveFundCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ReserveFundSettingDto?>(access.Error!);
        var current = await repo.ReserveFundAsync(r.ComplexId, ct);
        if (r.Kind == "none")
        {
            if (current is not null) repo.Remove(current);
            await repo.SaveChangesAsync(ct);
            return Result.Success<ReserveFundSettingDto?>(null);
        }
        var kind = r.Kind == "percent" ? ReserveFundKind.Percent : ReserveFundKind.Fixed;
        if (current is null)
        {
            current = new ReserveFundSetting { ComplexId = r.ComplexId };
            repo.Add(current);
        }
        current.Kind = kind;
        current.Value = r.Value!.Value;
        current.UpdatedAt = clock.GetUtcNow();
        await repo.SaveChangesAsync(ct);
        return Result.Success<ReserveFundSettingDto?>(new ReserveFundSettingDto(r.Kind!, current.Value));
    }
}
