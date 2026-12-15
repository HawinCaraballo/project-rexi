using FluentValidation;

namespace Rexi.Application.Auth;

/// <summary>Contraseña de al menos 8 caracteres (E06 › CU-1.06.04). Prima sobre docs/tasks: sin exigir mayúsculas ni números.</summary>
public static class PasswordRules
{
    public const int MinLength = 8;

    public static IRuleBuilderOptions<T, string> ValidNewPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Escribe una contraseña.")
            .MinimumLength(MinLength).WithMessage($"Usa al menos {MinLength} caracteres.");
}
