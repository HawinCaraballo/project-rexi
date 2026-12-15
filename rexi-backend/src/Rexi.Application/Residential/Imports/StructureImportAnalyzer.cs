using Rexi.Domain.Residential;
using Unit = Rexi.Domain.Residential.Unit;

namespace Rexi.Application.Residential.Imports;

/// <summary>Una fila válida, ya interpretada.</summary>
public sealed record ParsedUnit(
    int Row, string TowerName, string Number, int? Floor, decimal? AreaSqm, decimal? Coefficient, string? CoefficientReadFrom,
    decimal ParkingCoefficient, decimal StorageCoefficient, int AssignedParking, IReadOnlyList<string> ParkingSlots, string? Storage)
{
    public decimal TotalCoefficient => (Coefficient ?? 0) + ParkingCoefficient + StorageCoefficient;
}

public sealed record RowError(int Row, string? TowerName, string? Number, string Reason);

public sealed record UnitUpdate(ParsedUnit Unit, Guid UnitId, IReadOnlyList<string> Changes);

public sealed record UnitRef(string TowerName, string Number);

/// <summary>Paso 3 «Vista previa», calculado contra la estructura actual.</summary>
public sealed record ImportAnalysis(
    IReadOnlyList<string> NewTowers,
    IReadOnlyList<ParsedUnit> NewUnits,
    IReadOnlyList<UnitUpdate> Updates,
    int Unchanged,
    IReadOnlyList<RowError> Errors,
    IReadOnlyList<UnitRef> MissingInFile,
    decimal CoefficientSum,
    decimal? AnnualBudget);

/// <summary>
/// Reglas de CU-1.01.04: unidad repetida en el archivo = error en las dos filas; coeficiente en decimal o porcentaje;
/// re-importar actualiza por torre y número, nunca duplica ni borra; con cuota fija el coeficiente es opcional.
/// Una columna que no vino en el archivo no cambia lo que ya está guardado.
/// </summary>
public static class StructureImportAnalyzer
{
    public static ImportAnalysis Analyze(
        IReadOnlyList<ImportRow> rows, string? budgetText, FeeMethod method,
        IReadOnlyList<Tower> towers, IReadOnlyList<Unit> units)
    {
        var towerById = towers.ToDictionary(t => t.Id);
        var towerByName = towers.ToDictionary(t => t.Name.Trim(), StringComparer.OrdinalIgnoreCase);
        var existing = units.ToDictionary(u => Key(towerById[u.TowerId].Name, u.Number), StringComparer.OrdinalIgnoreCase);

        var errors = new List<RowError>();
        var parsed = new List<ParsedUnit>();
        foreach (var row in rows)
        {
            var current = row.Tower is { Length: > 0 } && row.Number is { Length: > 0 } ? existing.GetValueOrDefault(Key(row.Tower, row.Number)) : null;
            var (unit, reason) = Parse(row, method, current);
            if (reason is not null) errors.Add(new RowError(row.Row, Blank(row.Tower), Blank(row.Number), reason));
            else parsed.Add(unit!);
        }

        // La misma unidad dos veces en el archivo: las dos filas quedan con error.
        foreach (var dup in parsed.GroupBy(p => Key(p.TowerName, p.Number), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).ToList())
            foreach (var p in dup)
            {
                parsed.Remove(p);
                errors.Add(new RowError(p.Row, p.TowerName, p.Number, $"Unidad {p.Number} repetida en la {p.TowerName}"));
            }
        errors.Sort((a, b) => a.Row.CompareTo(b.Row));

        var newUnits = new List<ParsedUnit>();
        var updates = new List<UnitUpdate>();
        var unchanged = 0;
        var touched = new HashSet<Guid>();
        foreach (var p in parsed)
        {
            if (existing.TryGetValue(Key(p.TowerName, p.Number), out var u))
            {
                touched.Add(u.Id);
                var changes = Changes(u, p);
                if (changes.Count == 0) unchanged++;
                else updates.Add(new UnitUpdate(p, u.Id, changes));
            }
            else newUnits.Add(p);
        }

        var newTowers = newUnits.Select(p => p.TowerName)
            .Where(n => !towerByName.ContainsKey(n.Trim()))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var missing = units.Where(u => !touched.Contains(u.Id))
            .Select(u => new UnitRef(towerById[u.TowerId].Name, u.Number))
            .OrderBy(r => r.TowerName).ThenBy(r => r.Number.Length).ThenBy(r => r.Number).ToList();

        // Suma como quedaría: lo que no viene en el archivo se queda; lo que viene, con sus valores nuevos.
        var sum = units.Where(u => !touched.Contains(u.Id)).Sum(u => u.TotalCoefficient)
                  + parsed.Sum(p => p.TotalCoefficient);

        decimal? budget = ImportParsing.TryMoney(budgetText, out var b) ? b : null;
        return new ImportAnalysis(newTowers, newUnits, updates, unchanged, errors, missing, sum, budget);
    }

    private static (ParsedUnit?, string?) Parse(ImportRow r, FeeMethod method, Unit? current)
    {
        if (string.IsNullOrEmpty(r.Tower)) return (null, "Falta la torre");
        if (string.IsNullOrEmpty(r.Number)) return (null, "Falta el número de unidad");
        if (r.Tower.Length > 100 || r.Number.Length > 20) return (null, "La torre o el número es demasiado largo");

        int? floor = current?.Floor;
        if (r.Floor is not null)
        {
            if (r.Floor.Length == 0) floor = null;
            else if (ImportParsing.TryWhole(r.Floor, out var f)) floor = f;
            else return (null, "El piso debe ser un número");
        }

        decimal? area = current?.AreaSqm;
        if (r.Area is not null)
        {
            if (r.Area.Length == 0) area = null;
            else if (ImportParsing.TryNumber(r.Area, out var a) && a > 0 && a < 1_000_000) area = decimal.Round(a, 2);
            else return (null, "El área debe ser un número mayor que 0");
        }

        decimal? coefficient = current?.Coefficient;
        string? readFrom = null;
        if (r.Coefficient is not null)
        {
            if (r.Coefficient.Length == 0) coefficient = null;
            else if (ImportParsing.TryCoefficient(r.Coefficient, out var c, out readFrom)) coefficient = c;
            else return (null, "El coeficiente debe ser decimal o porcentaje, como 0,028125 o 2,8125 %");
        }
        if (method == FeeMethod.Coefficient && coefficient is null) return (null, "Falta el coeficiente");

        if (!OptionalCoefficient(r.ParkingCoefficient, current?.ParkingCoefficient ?? 0, out var parkingCoef))
            return (null, "El coeficiente del parqueadero debe ser decimal o porcentaje");
        if (!OptionalCoefficient(r.StorageCoefficient, current?.StorageCoefficient ?? 0, out var storageCoef))
            return (null, "El coeficiente del depósito debe ser decimal o porcentaje");

        var assigned = current?.AssignedParking ?? 0;
        if (r.AssignedParking is not null)
        {
            if (r.AssignedParking.Length == 0) assigned = 0;
            else if (ImportParsing.TryWhole(r.AssignedParking, out var n)) assigned = n;
            else return (null, "Parqueaderos asignados debe ser un número entero, 0 si no tiene");
        }

        IReadOnlyList<string> slots = r.ParkingSlots is null ? current?.ParkingSlots ?? [] : ImportParsing.Slots(r.ParkingSlots);
        if (slots.Count > assigned) return (null, $"Escribiste {slots.Count} parqueaderos y asignaste {assigned}");

        var storage = r.Storage is null ? current?.Storage : r.Storage.Length == 0 ? null : r.Storage;
        if (storage is { Length: > 20 }) return (null, "El depósito es demasiado largo");

        return (new ParsedUnit(r.Row, r.Tower, r.Number, floor, area, coefficient, readFrom, parkingCoef, storageCoef, assigned, slots, storage), null);
    }

    private static bool OptionalCoefficient(string? text, decimal current, out decimal value)
    {
        value = current;
        if (text is null) return true;
        if (text.Length == 0 || ImportParsing.TryNumber(text.TrimEnd('%'), out var zero) && zero == 0) { value = 0; return true; }
        if (!ImportParsing.TryCoefficient(text, out var c, out _)) return false;
        value = c;
        return true;
    }

    private static List<string> Changes(Unit u, ParsedUnit p)
    {
        var list = new List<string>();
        void Add<T>(string label, T before, T after, Func<T, string> show)
        {
            if (!EqualityComparer<T>.Default.Equals(before, after)) list.Add($"{label}: {show(before)} a {show(after)}");
        }
        string Pct(decimal? v) => v is null ? "sin dato" : ResidentialErrors.Percent(v.Value);
        string Num<T>(T? v) where T : struct => v is null ? "sin dato" : Convert.ToString(v, System.Globalization.CultureInfo.GetCultureInfo("es-CO"))!;

        Add("Piso", u.Floor, p.Floor, Num);
        Add("Área", u.AreaSqm, p.AreaSqm, v => v is null ? "sin dato" : $"{Num(v)} m²");
        Add("Coeficiente", u.Coefficient, p.Coefficient, Pct);
        Add("Coeficiente del parqueadero", u.ParkingCoefficient, p.ParkingCoefficient, v => Pct(v));
        Add("Coeficiente del depósito", u.StorageCoefficient, p.StorageCoefficient, v => Pct(v));
        Add("Parqueaderos", u.AssignedParking, p.AssignedParking, v => v.ToString());
        var before = string.Join(", ", u.ParkingSlots);
        var after = string.Join(", ", p.ParkingSlots);
        if (!string.Equals(before, after, StringComparison.OrdinalIgnoreCase))
            list.Add($"Identificación del parqueadero: {(before.Length == 0 ? "ninguna" : before)} a {(after.Length == 0 ? "ninguna" : after)}");
        Add("Depósito", u.Storage ?? "", p.Storage ?? "", v => v.Length == 0 ? "ninguno" : v);
        return list;
    }

    private static string Key(string tower, string number) => $"{tower.Trim()}\u0001{number.Trim()}";
    private static string? Blank(string? s) => string.IsNullOrEmpty(s) ? null : s;
}
