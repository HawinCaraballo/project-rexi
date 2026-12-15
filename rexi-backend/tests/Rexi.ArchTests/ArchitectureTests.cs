using NetArchTest.Rules;

namespace Rexi.ArchTests;

/// <summary>Reglas de arquitectura limpia: las dependencias solo apuntan hacia adentro.</summary>
public class ArchitectureTests
{
    private const string Domain = "Rexi.Domain";
    private const string Application = "Rexi.Application";
    private const string Infrastructure = "Rexi.Infrastructure";
    private const string Api = "Rexi.API";

    [Fact]
    public void El_dominio_no_depende_de_nada_del_proyecto() =>
        AssertOk(Types.InAssembly(typeof(Rexi.Domain.Common.BaseEntity).Assembly)
            .ShouldNot().HaveDependencyOnAny(Application, Infrastructure, Api, "Microsoft.EntityFrameworkCore").GetResult());

    [Fact]
    public void La_aplicacion_no_depende_de_infraestructura_ni_de_la_api() =>
        AssertOk(Types.InAssembly(typeof(Rexi.Application.DependencyInjection).Assembly)
            .ShouldNot().HaveDependencyOnAny(Infrastructure, Api, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore").GetResult());

    [Fact]
    public void La_infraestructura_no_depende_de_la_api() =>
        AssertOk(Types.InAssembly(typeof(Rexi.Infrastructure.DependencyInjection).Assembly)
            .ShouldNot().HaveDependencyOn(Api).GetResult());

    [Fact]
    public void Los_handlers_son_sealed() =>
        AssertOk(Types.InAssembly(typeof(Rexi.Application.DependencyInjection).Assembly)
            .That().HaveNameEndingWith("Handler").Should().BeSealed().GetResult());

    private static void AssertOk(TestResult result) =>
        Assert.True(result.IsSuccessful, "Rompen la regla: " + string.Join(", ", result.FailingTypeNames ?? []));
}
