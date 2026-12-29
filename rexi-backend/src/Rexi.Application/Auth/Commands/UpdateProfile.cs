using FluentValidation;
using MediatR;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Auth.Commands;

/// <summary>
/// Edita los datos de quien tiene la sesión: nombre completo y correo de ingreso (menú de perfil, CEO 2026-12-29).
/// Cambiar el correo pide la contraseña actual, porque con él se entra a la cuenta.
/// </summary>
public sealed record UpdateProfileCommand(string FullName, string Email, string? CurrentPassword) : IRequest<Result<UserProfileDto>>;

public sealed class UpdateProfileValidator : AbstractValidator<UpdateProfileCommand>
{
    public const int MaxName = 120;
    public const int MaxEmail = 254;

    public UpdateProfileValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("Escribe tu nombre completo.")
            .MaximumLength(MaxName).WithMessage($"Usa máximo {MaxName} caracteres.");
        RuleFor(x => x.Email).NotEmpty().WithMessage("Escribe tu correo.")
            .EmailAddress().WithMessage("Escribe un correo válido, por ejemplo nombre@correo.com.")
            .MaximumLength(MaxEmail).WithMessage($"Usa máximo {MaxEmail} caracteres.");
    }
}

public sealed class UpdateProfileHandler(IIdentityService identity, ICurrentUser current, IResidentRepository residents, IResidentialRepository complexes)
    : IRequestHandler<UpdateProfileCommand, Result<UserProfileDto>>
{
    public async Task<Result<UserProfileDto>> Handle(UpdateProfileCommand request, CancellationToken ct)
    {
        if (current.UserId is not { } userId || await identity.FindByIdAsync(userId, ct) is not { IsActive: true } user)
            return Result.Failure<UserProfileDto>(AuthErrors.Unauthenticated);

        var name = request.FullName.Trim();
        var email = ResidentRules.NormalEmail(request.Email);
        if (!string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrEmpty(request.CurrentPassword)) throw Field("currentPassword", "Escribe tu contraseña actual para cambiar el correo.");
            switch (await identity.CheckPasswordAsync(userId, request.CurrentPassword, ct))
            {
                case PasswordCheck.Success: break;
                case PasswordCheck.LockedOut: throw Field("currentPassword", AuthErrors.LockedOut.Title);
                default: throw Field("currentPassword", "La contraseña actual no coincide.");
            }
        }

        var errors = await identity.UpdateProfileAsync(userId, name, email, ct);
        if (errors.Count > 0) throw Field("email", "No se puede usar ese correo. Prueba con otro.");

        // El directorio y portería muestran el nombre de la ficha: se actualiza con el de la cuenta (*Supuesto*). El documento no cambia.
        foreach (var row in await residents.OfUserAsync(userId, ct))
        {
            if (await residents.GetAsync(row.Id, ct) is not { } resident) continue;
            resident.FullName = name;
            resident.Email = email;
        }
        await residents.SaveChangesAsync(ct);

        return Result.Success(await UserProfileDto.BuildAsync((await identity.FindByIdAsync(userId, ct))!, complexes, ct));
    }

    private static ValidationException Field(string property, string message) => new(new Dictionary<string, string[]> { [property] = [message] });
}
