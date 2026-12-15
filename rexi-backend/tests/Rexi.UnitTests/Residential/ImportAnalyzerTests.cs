using Rexi.Application.Common;
using Rexi.Application.Residential.Imports;
using Rexi.Domain.Residential;
using Unit = Rexi.Domain.Residential.Unit;

namespace Rexi.UnitTests.Residential;

public class ImportParsingTests
{
    [Theory]
    [InlineData("2,8125 %", "2.8125", null)]
    [InlineData("2.8125%", "2.8125", null)]
    [InlineData("2,8125", "2.8125", null)]
    [InlineData("0,028125", "2.8125", "0,028125")]
    [InlineData("0.028125", "2.8125", "0.028125")]
    public void El_coeficiente_se_lee_en_decimal_o_porcentaje(string text, string expected, string? readFrom)
    {
        Assert.True(ImportParsing.TryCoefficient(text, out var pct, out var from));
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), pct);
        Assert.Equal(readFrom, from);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("150 %")]
    public void Coeficiente_invalido(string text) => Assert.False(ImportParsing.TryCoefficient(text, out _, out _));

    [Theory]
    [InlineData("$ 307.200.000", 307_200_000)]
    [InlineData("307200000", 307_200_000)]
    [InlineData("307.200.000,50", 307_200_000.50)]
    public void El_presupuesto_se_lee_en_pesos(string text, double expected)
    {
        Assert.True(ImportParsing.TryMoney(text, out var v));
        Assert.Equal((decimal)expected, v);
    }

    [Fact]
    public void Los_encabezados_se_comparan_sin_tildes_ni_unidades() =>
        Assert.Equal(ImportParsing.Key("Área (m²)"), ImportParsing.Key("area"));

    [Fact]
    public void Falta_una_columna_obligatoria()
    {
        var file = new StructureFile(["Torre", "Número de unidad"], [new StructureFileRow(2, new Dictionary<string, string> { ["Torre"] = "Torre A", ["Número de unidad"] = "101" })], null);
        var result = StructureFileMapper.Map(file, FeeMethod.Coefficient);
        Assert.Equal("No pudimos leerlo: Falta la columna «Coeficiente». Copia tus datos en la plantilla y súbela de nuevo.", result.Error!.Title);
        Assert.True(StructureFileMapper.Map(file, FeeMethod.Fixed).IsSuccess);
    }
}

public class ImportAnalyzerTests
{
    private static readonly Guid ComplexId = Guid.NewGuid();
    private static readonly Tower TowerA = new() { ComplexId = ComplexId, Name = "Torre A", Floors = 5 };

    private static ImportRow Row(int row, string tower, string number, string? coef = "50 %", string? assigned = "1", string? slots = "P-1") =>
        new(row, tower, number, "1", "60", coef, null, null, assigned, slots, null);

    private static Unit Existing(string number, decimal coef, int assigned = 1, params string[] slots) => new()
    {
        ComplexId = ComplexId, TowerId = TowerA.Id, Number = number, Floor = 1, AreaSqm = 60, Coefficient = coef,
        AssignedParking = assigned, ParkingSlots = slots.ToList(),
    };

    [Fact]
    public void Unidad_repetida_en_el_archivo_deja_las_dos_filas_con_error()
    {
        var a = StructureImportAnalyzer.Analyze([Row(2, "Torre A", "101"), Row(3, "Torre A", "102"), Row(4, "Torre A", "101")],
            null, FeeMethod.Coefficient, [], []);

        Assert.Equal([2, 4], a.Errors.Select(e => e.Row));
        Assert.All(a.Errors, e => Assert.Equal("Unidad 101 repetida en la Torre A", e.Reason));
        Assert.Single(a.NewUnits);
        Assert.Equal(["Torre A"], a.NewTowers);
    }

    [Fact]
    public void Falta_el_coeficiente_solo_con_cuota_por_coeficiente()
    {
        var rows = new[] { Row(2, "Torre B", "506", coef: "") };
        Assert.Equal("Falta el coeficiente", StructureImportAnalyzer.Analyze(rows, null, FeeMethod.Coefficient, [], []).Errors.Single().Reason);
        Assert.Empty(StructureImportAnalyzer.Analyze(rows, null, FeeMethod.Fixed, [], []).Errors);
    }

    [Fact]
    public void Reimportar_actualiza_por_torre_y_numero_y_no_borra()
    {
        var a101 = Existing("101", 50, 1, "P-1");
        var a102 = Existing("102", 50, 1, "P-2");
        var a103 = Existing("103", 0.0001m);
        var rows = new[] { Row(2, "torre a", "101", slots: "P-1"), Row(3, "Torre A", "102", assigned: "2", slots: "P-2, P-3") };

        var a = StructureImportAnalyzer.Analyze(rows, null, FeeMethod.Coefficient, [TowerA], [a101, a102, a103]);

        Assert.Empty(a.NewUnits);
        Assert.Equal(1, a.Unchanged);
        var update = Assert.Single(a.Updates);
        Assert.Equal(a102.Id, update.UnitId);
        Assert.Contains("Parqueaderos: 1 a 2", update.Changes);
        Assert.Equal(new UnitRef("Torre A", "103"), Assert.Single(a.MissingInFile));
        Assert.Equal(100.0001m, a.CoefficientSum);
    }

    [Fact]
    public void Una_columna_que_no_vino_no_cambia_lo_guardado()
    {
        var a101 = Existing("101", 100, 1, "P-1");
        a101.Storage = "D-1";
        var row = new ImportRow(2, "Torre A", "101", null, null, "100 %", null, null, null, null, null);

        var a = StructureImportAnalyzer.Analyze([row], null, FeeMethod.Coefficient, [TowerA], [a101]);

        Assert.Equal(1, a.Unchanged);
        Assert.Empty(a.Updates);
    }

    [Fact]
    public void Lee_el_presupuesto_de_la_hoja_Conjunto() =>
        Assert.Equal(307_200_000m, StructureImportAnalyzer.Analyze([Row(2, "Torre A", "101")], "$ 307.200.000", FeeMethod.Coefficient, [], []).AnnualBudget);
}
