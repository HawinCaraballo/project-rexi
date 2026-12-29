using Rexi.Domain.Common;

namespace Rexi.Domain.Expenses;

// Control de gastos (openspec/changes/control-de-gastos; *Supuesto* hasta que el CEO apruebe el alcance).

/// <summary>Categoría de gasto de un conjunto («Aseo», «Vigilancia»…). Se crean con un catálogo inicial y la administración suma otras.</summary>
public sealed class ExpenseCategory : BaseEntity
{
    public Guid ComplexId { get; init; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
}

public static class ExpenseCatalog
{
    /// <summary>Catálogo inicial (*Supuesto*): lo que cualquier conjunto gasta.</summary>
    public static readonly IReadOnlyList<string> Defaults =
        ["Aseo", "Vigilancia", "Ascensores", "Servicios públicos", "Mantenimiento", "Administración", "Seguros"];
}

public enum ExpenseStatus
{
    Active,
    /// <summary>Anulado con motivo: sigue en el historial pero no suma en los totales.</summary>
    Voided,
}

public enum ExpenseEventKind
{
    Created,
    Edited,
    Voided,
    /// <summary>La administración deshizo la anulación.</summary>
    Undone,
}

/// <summary>Un paso del historial del gasto: quién y cuándo. No se edita.</summary>
public sealed class ExpenseEvent : BaseEntity
{
    public Guid ExpenseId { get; init; }
    public DateTimeOffset At { get; init; }
    public ExpenseEventKind Kind { get; init; }
    public required string By { get; init; }
    /// <summary>Qué cambió, o el motivo de la anulación.</summary>
    public string? Detail { get; init; }
}

/// <summary>
/// Gasto común del conjunto. No se borra: se anula con motivo. <c>xmin</c> (en la base) hace que dos ediciones a la vez
/// dejen una sola. El valor va en pesos enteros, como las cuotas.
/// </summary>
public sealed class Expense : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public Guid CategoryId { get; set; }
    public required string Description { get; set; }
    /// <summary>Solo el nombre: no se guardan datos personales de terceros.</summary>
    public required string Supplier { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Clave de la factura en <c>IStorageService</c>; opcional.</summary>
    public string? SupportKey { get; set; }
    public ExpenseStatus Status { get; private set; } = ExpenseStatus.Active;
    public string? VoidReason { get; private set; }
    public DateTimeOffset? VoidedAt { get; private set; }
    public List<ExpenseEvent> Events { get; init; } = [];

    public ExpenseEvent Created(string by, DateTimeOffset now) => new() { ExpenseId = Id, At = now, Kind = ExpenseEventKind.Created, By = by };

    /// <summary>Corrige el gasto y devuelve su evento con lo que cambió; null si está anulado o no cambió nada.</summary>
    public ExpenseEvent? Edit(Guid categoryId, string description, string supplier, DateOnly date, decimal amount, string? supportKey, string by, DateTimeOffset now)
    {
        if (Status != ExpenseStatus.Active) return null;
        var changes = new List<string>();
        if (categoryId != CategoryId) changes.Add("categoría");
        if (description != Description) changes.Add("descripción");
        if (supplier != Supplier) changes.Add("proveedor");
        if (date != ExpenseDate) changes.Add("fecha");
        if (amount != Amount) changes.Add("valor");
        if (supportKey is not null) changes.Add("soporte");
        if (changes.Count == 0) return null;
        CategoryId = categoryId;
        Description = description;
        Supplier = supplier;
        ExpenseDate = date;
        Amount = amount;
        if (supportKey is not null) SupportKey = supportKey;
        UpdatedAt = now;
        return new ExpenseEvent { ExpenseId = Id, At = now, Kind = ExpenseEventKind.Edited, By = by, Detail = string.Join(", ", changes) };
    }

    public ExpenseEvent? Void(string reason, string by, DateTimeOffset now)
    {
        if (Status != ExpenseStatus.Active || string.IsNullOrWhiteSpace(reason)) return null;
        Status = ExpenseStatus.Voided;
        VoidReason = reason.Trim();
        VoidedAt = now;
        UpdatedAt = now;
        return new ExpenseEvent { ExpenseId = Id, At = now, Kind = ExpenseEventKind.Voided, By = by, Detail = VoidReason };
    }

    /// <summary>Deshace la anulación recién hecha: vuelve a sumar en los totales.</summary>
    public ExpenseEvent? UndoVoid(string by, DateTimeOffset now)
    {
        var last = Events.MaxBy(e => e.At);
        if (Status != ExpenseStatus.Voided || last?.Kind != ExpenseEventKind.Voided || !UndoRules.Allows(last.By, last.At, by, now)) return null;
        Status = ExpenseStatus.Active;
        VoidReason = null;
        VoidedAt = null;
        UpdatedAt = now;
        return new ExpenseEvent { ExpenseId = Id, At = now, Kind = ExpenseEventKind.Undone, By = by };
    }
}

/// <summary>Presupuesto del año de una categoría.</summary>
public sealed class BudgetLine : BaseEntity
{
    public Guid ComplexId { get; init; }
    public int Year { get; init; }
    public Guid CategoryId { get; init; }
    public decimal Amount { get; set; }
}

public enum ReserveFundKind
{
    /// <summary>Porcentaje de lo recaudado en el mes.</summary>
    Percent,
    /// <summary>Valor fijo por mes.</summary>
    Fixed,
}

/// <summary>
/// Fondo de reserva del conjunto: se calcula al consultar, no mueve dinero. La Ley 675 pide un fondo de imprevistos de al
/// menos el 1 % del presupuesto (*a confirmar con el contador*).
/// </summary>
public sealed class ReserveFundSetting : BaseEntity
{
    public Guid ComplexId { get; init; }
    public ReserveFundKind Kind { get; set; }
    public decimal Value { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
