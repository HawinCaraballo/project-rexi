using Rexi.Application.Common;
using Rexi.Domain.Expenses;

namespace Rexi.Application.Expenses;

public interface IExpenseRepository
{
    Task<IReadOnlyList<ExpenseCategory>> CategoriesAsync(Guid complexId, CancellationToken ct);
    void Add(ExpenseCategory category);
    /// <summary>Crea las que falten, aunque otra petición las esté creando a la vez.</summary>
    Task AddMissingCategoriesAsync(Guid complexId, IReadOnlyList<string> names, DateTimeOffset now, CancellationToken ct);

    void Add(Expense expense);
    void Add(ExpenseEvent e);
    Task<Expense?> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Página de gastos; <c>month</c> (AAAA-MM) y categoría filtran. El total suma solo los activos del filtro.</summary>
    Task<(IReadOnlyList<Expense> Rows, int Total, decimal ActiveSum)> ListAsync(
        Guid complexId, string? month, Guid? categoryId, ExpenseStatus? status, int page, int pageSize, CancellationToken ct);

    /// <summary>Gastos activos del rango, ya proyectados (una sola consulta): fecha, categoría y valor.</summary>
    Task<IReadOnlyList<ExpenseFact>> FactsAsync(Guid complexId, DateOnly from, DateOnly to, CancellationToken ct);

    Task<IReadOnlyList<BudgetLine>> BudgetAsync(Guid complexId, int year, CancellationToken ct);
    void Add(BudgetLine line);
    void Remove(BudgetLine line);

    Task<ReserveFundSetting?> ReserveFundAsync(Guid complexId, CancellationToken ct);
    void Add(ReserveFundSetting setting);
    void Remove(ReserveFundSetting setting);

    Task SaveChangesAsync(CancellationToken ct);
}

public sealed record ExpenseFact(DateOnly Date, Guid CategoryId, decimal Amount);

public sealed record ExpenseCategoryDto(Guid Id, string Name);

public sealed record ExpenseEventDto(DateTimeOffset At, ExpenseEventKind Kind, string By, string? Detail);

public sealed record ExpenseDto(
    Guid Id, Guid CategoryId, string Category, string Description, string Supplier, DateOnly Date, decimal Amount, ExpenseStatus Status,
    bool HasSupport, string? VoidReason, bool NoBudget);

public sealed record ExpenseDetailDto(ExpenseDto Expense, IReadOnlyList<ExpenseEventDto> Events);

/// <summary><c>Total</c>: suma de los gastos activos del filtro, no solo de la página.</summary>
public sealed record ExpenseListDto(PagedResult<ExpenseDto> Page, decimal Total);

public sealed record BudgetRowDto(Guid CategoryId, string Category, decimal Budgeted, decimal Executed, decimal Available, int? Percent, bool NoBudget);

public sealed record BudgetDto(int Year, IReadOnlyList<BudgetRowDto> Rows, decimal TotalBudgeted, decimal TotalExecuted);

public sealed record BudgetLineInput(Guid? CategoryId, decimal? Amount);

public sealed record ReserveFundSettingDto(string Kind, decimal Value);

public sealed record CategoryAmountDto(Guid CategoryId, string Category, decimal Amount);

public sealed record ExpenseMonthDto(string Month, decimal Total, decimal Collected, IReadOnlyList<CategoryAmountDto> ByCategory);

public sealed record ReserveMonthDto(string Month, decimal Contribution, decimal Balance);

public sealed record ReserveFundReportDto(string Kind, decimal Value, IReadOnlyList<ReserveMonthDto> Months, decimal Balance);

/// <summary>Reporte de gastos por rango de meses: cada mes del rango sale, aunque tenga $0.</summary>
public sealed record ExpenseReportDto(
    string From, string To, IReadOnlyList<ExpenseMonthDto> Months, IReadOnlyList<CategoryAmountDto> ByCategory, decimal Total, decimal TotalCollected,
    ReserveFundReportDto? Reserve);

public static class ExpenseErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Este gasto no existe. Actualiza la lista.");
    public static readonly Error NotActive = new(ErrorKind.Conflict, "Este gasto ya está anulado. Actualiza la lista.");
    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer. Actualiza la página.");
    public static readonly Error SupportMissing = new(ErrorKind.NotFound, "Este gasto no tiene soporte.");
    public const string FutureDate = "No puede ser una fecha futura";
}
