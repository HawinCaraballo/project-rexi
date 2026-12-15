using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Application.Auth.Commands;

/// <summary>Pide el enlace de recuperación. Siempre responde igual: no revela si el correo existe (E06 › CU-1.06.05).</summary>
public sealed record ForgotPasswordCommand(string Email) : IRequest<Result>;

public sealed class ForgotPasswordValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordValidator() =>
        RuleFor(x => x.Email).NotEmpty().WithMessage("Escribe tu correo.")
            .EmailAddress().WithMessage("Escribe un correo válido, por ejemplo nombre@correo.com.");
}

public sealed class ForgotPasswordHandler(IIdentityService identity, IEmailService email) : IRequestHandler<ForgotPasswordCommand, Result>
{
    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken ct)
    {
        var user = await identity.FindByEmailAsync(request.Email.Trim(), ct);
        if (user is { IsActive: true })
        {
            var token = await identity.GeneratePasswordResetTokenAsync(user.Id, ct);
            await email.SendPasswordResetAsync(user.Email, user.FullName, token, ct);
        }
        return Result.Success();
    }
}

/// <summary>Crea la contraseña nueva con el enlace del correo (dura 1 hora).</summary>
public sealed record ResetPasswordCommand(string Email, string Token, string NewPassword) : IRequest<Result>;

public sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).ValidNewPassword();
    }
}

public sealed class ResetPasswordHandler(IIdentityService identity) : IRequestHandler<ResetPasswordCommand, Result>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken ct)
    {
        var user = await identity.FindByEmailAsync(request.Email.Trim(), ct);
        if (user is null) return Result.Failure(AuthErrors.InvalidResetLink);
        var errors = await identity.ResetPasswordAsync(user.Id, request.Token, request.NewPassword, ct);
        return errors.Count == 0 ? Result.Success() : Result.Failure(AuthErrors.InvalidResetLink);
    }
}

/// <summary>Cambia la contraseña de quien ya ingresó.</summary>
public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : IRequest<Result>;

public sealed class ChangePasswordValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Escribe tu contraseña actual.");
        RuleFor(x => x.NewPassword).ValidNewPassword();
    }
}

public sealed class ChangePasswordHandler(IIdentityService identity, ICurrentUser current) : IRequestHandler<ChangePasswordCommand, Result>
{
    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken ct)
    {
        if (current.UserId is not { } userId) return Result.Failure(AuthErrors.Unauthenticated);
        var errors = await identity.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword, ct);
        return errors.Count == 0
            ? Result.Success()
            : Result.Failure(new Error(ErrorKind.Validation, "La contraseña actual no coincide."));
    }
}
