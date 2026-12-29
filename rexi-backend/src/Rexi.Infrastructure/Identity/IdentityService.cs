using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Infrastructure.Identity;

public sealed class IdentityService(UserManager<AppUser> users, TimeProvider clock) : IIdentityService
{
    public async Task<AuthUser?> FindByEmailAsync(string email, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(email);
        return user is null ? null : await ToAuthUser(user);
    }

    public async Task<AuthUser?> FindByIdAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.Users.SingleOrDefaultAsync(u => u.Id == userId, ct);
        return user is null ? null : await ToAuthUser(user);
    }

    public async Task<PasswordCheck> CheckPasswordAsync(Guid userId, string password, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return PasswordCheck.Invalid;
        if (!user.IsActive) return PasswordCheck.Inactive;
        if (await users.IsLockedOutAsync(user)) return PasswordCheck.LockedOut;

        if (await users.CheckPasswordAsync(user, password))
        {
            await users.ResetAccessFailedCountAsync(user);
            return user.TemporaryPasswordExpiresAt is not { } end ? PasswordCheck.Success
                : end < clock.GetUtcNow() ? PasswordCheck.TemporaryExpired
                : PasswordCheck.Temporary;
        }

        await users.AccessFailedAsync(user);
        return await users.IsLockedOutAsync(user) ? PasswordCheck.LockedOut : PasswordCheck.Invalid;
    }

    public async Task<string> GeneratePasswordResetTokenAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException("Usuario inexistente.");
        return await users.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<IReadOnlyList<string>> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return ["invalid"];
        var result = await users.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded)
        {
            user.TemporaryPasswordExpiresAt = null;
            await users.ResetAccessFailedCountAsync(user);
            await users.UpdateAsync(user);
        }
        return Errors(result);
    }

    public async Task<IReadOnlyList<string>> SetOwnPasswordAsync(Guid userId, string newPassword, CancellationToken ct) =>
        await ResetPasswordAsync(userId, await GeneratePasswordResetTokenAsync(userId, ct), newPassword, ct);

    public async Task<IReadOnlyList<string>> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return ["invalid"];
        return Errors(await users.ChangePasswordAsync(user, currentPassword, newPassword));
    }

    public async Task<IReadOnlyList<string>> UpdateProfileAsync(Guid userId, string fullName, string email, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return ["invalid"];
        user.FullName = fullName;
        // El usuario de ingreso es el correo: se cambian juntos y UpdateAsync valida que no esté repetido.
        user.Email = email;
        user.UserName = email;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        return Errors(await users.UpdateAsync(user));
    }

    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> CreateUserAsync(string email, string fullName, string role, Guid complexId, string password, CancellationToken ct)
    {
        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = fullName, ComplexId = complexId };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded) return (null, Errors(created));
        await users.AddToRoleAsync(user, role);
        return (user.Id, []);
    }

    private async Task<AuthUser> ToAuthUser(AppUser user)
    {
        var role = (await users.GetRolesAsync(user)).FirstOrDefault() ?? "";
        return new AuthUser(user.Id, user.Email ?? "", user.FullName, role, user.ComplexId, user.IsActive);
    }

    private static IReadOnlyList<string> Errors(IdentityResult result) => result.Errors.Select(e => e.Code).ToList();
}
