using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Staff;
using Rexi.Domain.Enums;
using Rexi.Domain.Residential;
using Rexi.Infrastructure.Identity;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Staff;

public sealed class StaffRepository(RexiDbContext db, UserManager<AppUser> users, IPasswordHasher<AppUser> hasher, TimeProvider clock) : IStaffRepository
{
    /// <summary>F9b: 5 intentos fallidos bloquean 16 minutos.</summary>
    private static readonly TimeSpan PinLockout = TimeSpan.FromMinutes(16);

    public async Task<IReadOnlyList<StaffRow>> ListAsync(Guid complexId, CancellationToken ct)
    {
        var people =
            from u in db.Users.AsNoTracking()
            join ur in db.UserRoles on u.Id equals ur.UserId
            join r in db.Roles on ur.RoleId equals r.Id
            select new { User = u, Role = r.Name };
        var admins = await (
            from m in db.ComplexManagers.IgnoreQueryFilters().AsNoTracking()
            where m.ComplexId == complexId
            join p in people on m.UserId equals p.User.Id
            where p.Role == Roles.Admin
            join s in db.StaffProfiles.AsNoTracking() on p.User.Id equals s.UserId into profiles
            from s in profiles.DefaultIfEmpty()
            select new { p.User, Active = p.User.IsActive && m.DeactivatedAt == null, Profile = s }).ToListAsync(ct);
        var guards = await (
            from p in people
            where p.Role == Roles.Guard && p.User.ComplexId == complexId
            join s in db.StaffProfiles.AsNoTracking() on p.User.Id equals s.UserId into profiles
            from s in profiles.DefaultIfEmpty()
            select new { p.User, Active = p.User.IsActive, Profile = s }).ToListAsync(ct);
        var onDuty = await db.GateShifts.Where(s => s.ComplexId == complexId && s.ClosedAt == null).ToDictionaryAsync(s => s.GuardUserId, s => s.OpenedAt, ct);

        return admins.Select(x => Row(x.User, StaffRole.Admin, x.Active, x.Profile))
            .Concat(guards.Select(x => Row(x.User, StaffRole.Guard, x.Active, x.Profile) with { ShiftOpenedAt = onDuty.TryGetValue(x.User.Id, out var opened) ? opened : null }))
            .OrderBy(r => r.FullName, StringComparer.Create(new System.Globalization.CultureInfo("es-CO"), ignoreCase: true))
            .ToList();
    }

    private static StaffRow Row(AppUser u, StaffRole role, bool active, StaffProfile? profile) =>
        new(u.Id, u.FullName, u.Email ?? "", role, active, u.LockoutEnd, u.TemporaryPasswordExpiresAt is not null, profile);

    public async Task<IReadOnlyList<Guid>> ComplexesOfAsync(Guid userId, CancellationToken ct)
    {
        var ids = await db.ComplexManagers.IgnoreQueryFilters().Where(m => m.UserId == userId).Select(m => m.ComplexId).ToListAsync(ct);
        if (await db.Users.Where(u => u.Id == userId).Select(u => u.ComplexId).SingleOrDefaultAsync(ct) is { } own) ids.Add(own);
        return ids.Distinct().ToList();
    }

    public async Task<Guid?> CreateAsync(NewStaff staff, string password, string? pin, DateTimeOffset expiresAt, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = new AppUser
        {
            UserName = staff.Email, Email = staff.Email, EmailConfirmed = true, FullName = staff.FullName, ComplexId = staff.ComplexId,
            TemporaryPasswordExpiresAt = expiresAt,
        };
        if (!(await users.CreateAsync(user, password)).Succeeded) return null;
        await users.AddToRoleAsync(user, StaffRules.RoleName(staff.Role));
        if (staff.Role == StaffRole.Admin) db.ComplexManagers.Add(new ComplexManager { ComplexId = staff.ComplexId, UserId = user.Id });
        db.StaffProfiles.Add(new StaffProfile
        {
            UserId = user.Id, ComplexId = staff.ComplexId, Document = staff.Document, Phone = staff.Phone, SecurityCompany = staff.SecurityCompany,
            Username = pin is null ? null : await FreeUsernameAsync(staff.FullName, ct),
            PinHash = pin is null ? null : hasher.HashPassword(user, pin),
            TemporaryPinExpiresAt = pin is null ? null : expiresAt,
            DataAuthorizedAt = staff.Now, CreatedAt = staff.Now, CreatedBy = staff.CreatedBy,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return user.Id;
    }

    /// <summary>jdiaz, y si ya existe, jdiaz2, jdiaz3… Único en toda la plataforma: en la caseta no se elige el conjunto.</summary>
    private async Task<string> FreeUsernameAsync(string fullName, CancellationToken ct)
    {
        var name = GatePin.UsernameFor(fullName);
        var taken = (await db.StaffProfiles.Where(s => s.Username != null && s.Username.StartsWith(name)).Select(s => s.Username!).ToListAsync(ct)).ToHashSet();
        if (!taken.Contains(name)) return name;
        var n = 2;
        while (taken.Contains($"{name}{n}")) n++;
        return $"{name}{n}";
    }

    public async Task LinkAdminAsync(Guid complexId, Guid userId, CancellationToken ct)
    {
        db.ComplexManagers.Add(new ComplexManager { ComplexId = complexId, UserId = userId });
        await db.SaveChangesAsync(ct);
    }

    public async Task ResetPasswordAsync(Guid userId, string password, DateTimeOffset expiresAt, CancellationToken ct)
    {
        var user = await UserAsync(userId);
        // Primero la marca de temporal: si algo falla después, la cuenta nunca queda con esta contraseña como definitiva.
        user.TemporaryPasswordExpiresAt = expiresAt;
        var result = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), password);
        if (!result.Succeeded) throw new InvalidOperationException("No se pudo restablecer la contraseña.");
        await UnlockAsync(user);
    }

    public async Task ResetPinAsync(Guid complexId, Guid userId, string pin, DateTimeOffset expiresAt, CancellationToken ct)
    {
        var user = await UserAsync(userId);
        var profile = await db.StaffProfiles.SingleOrDefaultAsync(s => s.UserId == userId, ct);
        if (profile is null) db.StaffProfiles.Add(profile = new StaffProfile { UserId = userId, ComplexId = complexId, CreatedAt = clock.GetUtcNow() });
        profile.Username ??= await FreeUsernameAsync(user.FullName, ct);
        profile.PinHash = hasher.HashPassword(user, pin);
        profile.TemporaryPinExpiresAt = expiresAt;
        await db.SaveChangesAsync(ct);
        await UnlockAsync(user);
    }

    public async Task DeactivateAsync(Guid complexId, Guid userId, StaffRole role, DateTimeOffset now, CancellationToken ct)
    {
        var user = await UserAsync(userId);
        if (role == StaffRole.Admin)
        {
            var links = await db.ComplexManagers.IgnoreQueryFilters().Where(m => m.UserId == userId).ToListAsync(ct);
            links.Single(m => m.ComplexId == complexId).DeactivatedAt = now;
            // Si administra otros conjuntos, sigue ingresando a esos.
            var other = links.FirstOrDefault(m => m.DeactivatedAt is null);
            if (other is null) user.IsActive = false;
            else if (user.ComplexId == complexId) user.ComplexId = other.ComplexId;
        }
        else
        {
            user.IsActive = false;
        }
        user.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
    }

    public async Task ActivateAsync(Guid complexId, Guid userId, StaffRole role, CancellationToken ct)
    {
        var user = await UserAsync(userId);
        if (role == StaffRole.Admin)
            (await db.ComplexManagers.IgnoreQueryFilters().SingleAsync(m => m.ComplexId == complexId && m.UserId == userId, ct)).DeactivatedAt = null;
        // Estaba sin ningún conjunto activo: este vuelve a ser el suyo.
        if (!user.IsActive) user.ComplexId = complexId;
        user.IsActive = true;
        user.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    public async Task<AuthUser?> FindByUsernameAsync(string username, CancellationToken ct)
    {
        var id = await db.StaffProfiles.Where(s => s.Username == username).Select(s => (Guid?)s.UserId).SingleOrDefaultAsync(ct);
        if (id is null || await users.FindByIdAsync(id.Value.ToString()) is not { } user) return null;
        return new AuthUser(user.Id, user.Email ?? "", user.FullName, Roles.Guard, user.ComplexId, user.IsActive);
    }

    public async Task<PasswordCheck> CheckPinAsync(Guid userId, string pin, CancellationToken ct)
    {
        var user = await UserAsync(userId);
        var profile = await db.StaffProfiles.AsNoTracking().SingleAsync(s => s.UserId == userId, ct);
        if (!user.IsActive || profile.PinHash is null) return PasswordCheck.Inactive;
        if (await users.IsLockedOutAsync(user)) return PasswordCheck.LockedOut;
        if (hasher.VerifyHashedPassword(user, profile.PinHash, pin) != PasswordVerificationResult.Failed)
        {
            await users.ResetAccessFailedCountAsync(user);
            return profile.TemporaryPinExpiresAt is not { } end ? PasswordCheck.Success
                : end < clock.GetUtcNow() ? PasswordCheck.TemporaryExpired
                : PasswordCheck.Temporary;
        }
        await users.AccessFailedAsync(user);
        if (!await users.IsLockedOutAsync(user)) return PasswordCheck.Invalid;
        await users.SetLockoutEndDateAsync(user, clock.GetUtcNow().Add(PinLockout));
        return PasswordCheck.LockedOut;
    }

    public async Task SetOwnPinAsync(Guid userId, string pin, CancellationToken ct)
    {
        var profile = await db.StaffProfiles.SingleAsync(s => s.UserId == userId, ct);
        profile.PinHash = hasher.HashPassword(await UserAsync(userId), pin);
        profile.TemporaryPinExpiresAt = null;
        await db.SaveChangesAsync(ct);
    }

    private async Task<AppUser> UserAsync(Guid userId) =>
        await users.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException("Usuario inexistente.");

    private async Task UnlockAsync(AppUser user)
    {
        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
    }
}
