using NSubstitute;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Commands;
using Rexi.Domain.Enums;
using Rexi.Domain.Residential;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.UnitTests.Residential;

public class ResidentialRulesTests
{
    [Theory]
    [InlineData("99.99", true)]
    [InlineData("100.01", true)]
    [InlineData("100", true)]
    [InlineData("99.98", false)]
    [InlineData("100.02", false)]
    public void La_suma_cuadra_entre_99_99_y_100_01(string sum, bool balanced) =>
        Assert.Equal(balanced, Coefficients.IsBalanced(decimal.Parse(sum, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Estado_de_la_estructura()
    {
        Assert.Equal(StructureStatus.Empty, ComplexAccess.StatusOf(FeeMethod.Coefficient, 0, 0));
        Assert.Equal(StructureStatus.Ready, ComplexAccess.StatusOf(FeeMethod.Coefficient, 40, 100));
        Assert.Equal(StructureStatus.Unbalanced, ComplexAccess.StatusOf(FeeMethod.Coefficient, 40, 97.5m));
        Assert.Equal(StructureStatus.Ready, ComplexAccess.StatusOf(FeeMethod.Fixed, 40, 0));
    }

    [Fact]
    public void El_porcentaje_se_escribe_en_espanol() =>
        Assert.Equal("102,8125 %", ResidentialErrors.Percent(102.8125m));

    [Theory]
    [InlineData("900123456-7", true)]
    [InlineData("900.123.456-7", true)]
    [InlineData("900123456", false)]
    [InlineData("90012345-7", false)]
    public void El_NIT_pide_digito_de_verificacion(string nit, bool valid)
    {
        var result = new CreateComplexValidator().Validate(Complex(nit: nit));
        Assert.Equal(valid, result.Errors.All(e => e.PropertyName != "Nit"));
    }

    [Fact]
    public void Cuota_por_coeficiente_pide_presupuesto_y_la_fija_pide_el_valor()
    {
        var porCoeficiente = new CreateComplexValidator().Validate(Complex(budget: null));
        Assert.Contains(porCoeficiente.Errors, e => e.ErrorMessage == "Escribe el presupuesto anual aprobado");

        var fija = new CreateComplexValidator().Validate(Complex(method: FeeMethod.Fixed, budget: null, fee: null));
        Assert.Contains(fija.Errors, e => e.ErrorMessage == "Escribe el valor de la cuota mensual");
    }

    [Fact]
    public void Mas_parqueaderos_que_los_asignados_es_error()
    {
        var result = new CreateUnitValidator().Validate(UnitCmd(Guid.NewGuid(), assigned: 1, slots: ["P-1", "P-2"]));
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Escribiste 2 parqueaderos y asignaste 1");
    }

    private static CreateComplexCommand Complex(string nit = "900123456-7", FeeMethod method = FeeMethod.Coefficient, decimal? budget = 1_000_000, decimal? fee = null) =>
        new("Conjunto de prueba", nit, "Calle 1 # 2-3", "Montería", method, budget, fee);

    internal static CreateUnitCommand UnitCmd(Guid complexId, Guid? towerId = null, string number = "101", decimal? coefficient = 2.5m,
        int assigned = 0, IReadOnlyList<string>? slots = null, bool confirm = false) =>
        new(complexId, towerId, towerId is null ? "Torre A" : null, number, 1, 60, coefficient, 0, 0, assigned, slots, null, confirm);
}

public class CreateUnitHandlerTests
{
    private readonly IResidentialRepository _repo = Substitute.For<IResidentialRepository>();
    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private readonly Complex _complex = new() { Name = "C", Nit = "900123456-7", Address = "x", City = "y", AnnualBudget = 1 };
    private readonly Tower _tower;

    public CreateUnitHandlerTests()
    {
        _tower = new Tower { ComplexId = _complex.Id, Name = "Torre A", Floors = 5 };
        var userId = Guid.NewGuid();
        _user.UserId.Returns(userId);
        _user.Role.Returns(Roles.Admin);
        _repo.GetComplexAsync(_complex.Id, default).ReturnsForAnyArgs(_complex);
        _repo.IsManagerAsync(_complex.Id, userId, default).ReturnsForAnyArgs(true);
        _repo.GetTowerAsync(_tower.Id, default).ReturnsForAnyArgs(_tower);
    }

    private CreateUnitHandler Handler() => new(_repo, _user, TimeProvider.System);

    [Fact]
    public async Task Unidad_repetida_en_la_torre_es_error_del_campo_numero()
    {
        _repo.UnitExistsAsync(_tower.Id, "101", default).ReturnsForAnyArgs(true);
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            Handler().Handle(ResidentialRulesTests.UnitCmd(_complex.Id, _tower.Id), default));
        Assert.Equal("La unidad 101 ya existe en la Torre A", ex.Errors["number"].Single());
    }

    [Fact]
    public async Task Si_la_suma_no_cuadra_pide_confirmar()
    {
        _repo.CoefficientSumAsync(_complex.Id, null, default).ReturnsForAnyArgs(100m);
        var result = await Handler().Handle(ResidentialRulesTests.UnitCmd(_complex.Id, _tower.Id), default);

        Assert.Equal(ErrorKind.Conflict, result.Error!.Kind);
        Assert.Equal(102.5m, result.Error.Extensions!["coefficientSum"]);
        _repo.DidNotReceiveWithAnyArgs().AddUnit(default!);
    }

    [Fact]
    public async Task Guardar_de_todos_modos_guarda_aunque_no_cuadre()
    {
        _repo.CoefficientSumAsync(_complex.Id, null, default).ReturnsForAnyArgs(100m);
        var result = await Handler().Handle(ResidentialRulesTests.UnitCmd(_complex.Id, _tower.Id, confirm: true), default);

        Assert.True(result.IsSuccess);
        _repo.ReceivedWithAnyArgs(1).AddUnit(default!);
    }

    [Fact]
    public async Task Con_cuota_fija_el_coeficiente_es_opcional_y_no_se_valida_la_suma()
    {
        _complex.FeeMethod = FeeMethod.Fixed;
        var result = await Handler().Handle(ResidentialRulesTests.UnitCmd(_complex.Id, _tower.Id, coefficient: null), default);

        Assert.True(result.IsSuccess);
        await _repo.DidNotReceiveWithAnyArgs().CoefficientSumAsync(default, default, default);
    }

    [Fact]
    public async Task Con_cuota_por_coeficiente_el_coeficiente_es_obligatorio()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            Handler().Handle(ResidentialRulesTests.UnitCmd(_complex.Id, _tower.Id, coefficient: null), default));
        Assert.Equal("Escribe el coeficiente, como 2,8125 %", ex.Errors["coefficient"].Single());
    }

    [Fact]
    public async Task Un_conjunto_ajeno_responde_no_encontrado()
    {
        _repo.IsManagerAsync(default, default, default).ReturnsForAnyArgs(false);
        var result = await Handler().Handle(ResidentialRulesTests.UnitCmd(_complex.Id, _tower.Id), default);
        Assert.Equal(ErrorKind.NotFound, result.Error!.Kind);
    }
}
