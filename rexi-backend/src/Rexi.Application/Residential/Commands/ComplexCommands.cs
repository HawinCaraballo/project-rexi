using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential.Dtos;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential.Commands;

/// <summary>Datos del conjunto: crear y editar usan los mismos campos (A0 Crear conjunto, A2 Datos del conjunto).</summary>
public interface IComplexData
{
    string Name { get; }
    string Nit { get; }
    string Address { get; }
    string City { get; }
    FeeMethod FeeMethod { get; }
    decimal? AnnualBudget { get; }
    decimal? FixedMonthlyFee { get; }
    int PaymentDeadlineDay { get; }
}

/// <summary>Crear un conjunto (E01 › CU-1.01.02). Quien lo crea queda como su administradora.</summary>
public sealed record CreateComplexCommand(
    string Name, string Nit, string Address, string City, FeeMethod FeeMethod,
    decimal? AnnualBudget, decimal? FixedMonthlyFee, int PaymentDeadlineDay = Complex.DefaultPaymentDeadlineDay)
    : IRequest<Result<ComplexDto>>, IComplexData;

/// <summary>Editar los datos del conjunto. Un presupuesto nuevo aplica desde la próxima cuota que se genere (*Supuesto* del prototipo).</summary>
public sealed record UpdateComplexCommand(
    Guid Id, string Name, string Nit, string Address, string City, FeeMethod FeeMethod,
    decimal? AnnualBudget, decimal? FixedMonthlyFee, int PaymentDeadlineDay = Complex.DefaultPaymentDeadlineDay)
    : IRequest<Result<ComplexDto>>, IComplexData;

/// <summary>Reglas de F1 › A0, con los textos de NuevoConjunto.tsx.</summary>
public static partial class ComplexRules
{
    [GeneratedRegex(@"^\d{3}\.?\d{3}\.?\d{3}-\d$")]
    public static partial Regex Nit();

    public static void Apply<T>(AbstractValidator<T> v) where T : IComplexData
    {
        v.RuleFor(x => x.Name).NotEmpty().WithMessage("Escribe el nombre del conjunto").MaximumLength(200);
        v.RuleFor(x => x.Nit).NotEmpty().WithMessage("Escribe el NIT")
            .Must(n => n is null || Nit().IsMatch(n.Trim())).WithMessage("Escríbelo con el dígito de verificación, como 900123456-7");
        v.RuleFor(x => x.City).NotEmpty().WithMessage("Escribe la ciudad").MaximumLength(100);
        v.RuleFor(x => x.Address).NotEmpty().WithMessage("Escribe la dirección").MaximumLength(300);
        v.RuleFor(x => x.FeeMethod).IsInEnum();
        const string budget = "Escribe el presupuesto anual aprobado";
        const string fee = "Escribe el valor de la cuota mensual";
        v.RuleFor(x => x.AnnualBudget).NotNull().WithMessage(budget).GreaterThan(0).WithMessage(budget)
            .When(x => x.FeeMethod == FeeMethod.Coefficient);
        v.RuleFor(x => x.FixedMonthlyFee).NotNull().WithMessage(fee).GreaterThan(0).WithMessage(fee)
            .When(x => x.FeeMethod == FeeMethod.Fixed);
        v.RuleFor(x => x.PaymentDeadlineDay).InclusiveBetween(1, 28).WithMessage("Del 1 al 28, para que exista en todos los meses");
    }

    public static void CopyTo(IComplexData d, Complex c)
    {
        c.Name = d.Name.Trim();
        c.Nit = d.Nit.Trim();
        c.Address = d.Address.Trim();
        c.City = d.City.Trim();
        c.FeeMethod = d.FeeMethod;
        // Se guarda solo el valor del método elegido: así nunca queda un presupuesto viejo «escondido».
        c.AnnualBudget = d.FeeMethod == FeeMethod.Coefficient ? d.AnnualBudget : null;
        c.FixedMonthlyFee = d.FeeMethod == FeeMethod.Fixed ? d.FixedMonthlyFee : null;
        c.PaymentDeadlineDay = d.PaymentDeadlineDay;
    }
}

public sealed class CreateComplexValidator : AbstractValidator<CreateComplexCommand>
{
    public CreateComplexValidator() => ComplexRules.Apply(this);
}

public sealed class UpdateComplexValidator : AbstractValidator<UpdateComplexCommand>
{
    public UpdateComplexValidator() => ComplexRules.Apply(this);
}

public sealed class CreateComplexHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<CreateComplexCommand, Result<ComplexDto>>
{
    public async Task<Result<ComplexDto>> Handle(CreateComplexCommand request, CancellationToken ct)
    {
        if (user.UserId is not { } managerId) return Result.Failure<ComplexDto>(new Error(ErrorKind.Unauthorized, "Debes ingresar."));
        var complex = new Complex { Name = "", Nit = "", Address = "", City = "" };
        ComplexRules.CopyTo(request, complex);
        repo.AddComplex(complex, managerId);
        await repo.SaveChangesAsync(ct);
        return Result.Success(ComplexDto.From(complex));
    }
}

public sealed class UpdateComplexHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<UpdateComplexCommand, Result<ComplexDto>>
{
    public async Task<Result<ComplexDto>> Handle(UpdateComplexCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.Id, ct);
        if (loaded.IsFailure) return Result.Failure<ComplexDto>(loaded.Error!);
        ComplexRules.CopyTo(request, loaded.Value!);
        await repo.SaveChangesAsync(ct);
        return Result.Success(ComplexDto.From(loaded.Value!));
    }
}
