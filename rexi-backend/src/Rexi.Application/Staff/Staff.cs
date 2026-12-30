using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Gate;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Enums;
using Rexi.Domain.Gate;

namespace Rexi.Application.Staff;

/// <summary>Usuarios de administración y portería del conjunto (A8 › Usuarios; CEO, 2026-12-29).</summary>
public sealed record ListStaffQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<StaffUserDto>>>;

public sealed class ListStaffHandler(IResidentialRepository repo, IStaffRepository staff, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ListStaffQuery, Result<IReadOnlyList<StaffUserDto>>>
{
    public async Task<Result<IReadOnlyList<StaffUserDto>>> Handle(ListStaffQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<IReadOnlyList<StaffUserDto>>(loaded.Error!);
        var now = clock.GetUtcNow();
        return Result.Success<IReadOnlyList<StaffUserDto>>([.. (await staff.ListAsync(request.ComplexId, ct)).Select(r => StaffUserDto.From(r, now, user.UserId))]);
    }
}

/// <summary>
/// Crea una cuenta de administración o de portería. Devuelve la contraseña temporal (y en portería el usuario y el PIN), que se ven una sola vez.
/// </summary>
public sealed record CreateStaffCommand(
    Guid ComplexId, StaffRole? Role, string? Name, string? Document, string? Phone, string? Email, string? SecurityCompany, bool DataAuthorized)
    : IRequest<Result<StaffAccessDto>>;

public sealed partial class CreateStaffValidator : AbstractValidator<CreateStaffCommand>
{
    public CreateStaffValidator()
    {
        RuleFor(x => x.Role).Must(r => r is StaffRole.Admin or StaffRole.Guard).WithMessage("Elige el rol");
        RuleFor(x => x.Name).Must(n => n?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length > 1).WithMessage("Escribe el nombre y el apellido")
            .MaximumLength(120).WithMessage("Usa máximo 120 caracteres");
        RuleFor(x => x.Document).NotEmpty().WithMessage("Escribe el documento").MaximumLength(30).WithMessage("Usa máximo 30 caracteres");
        RuleFor(x => x.Phone).Must(p => MobileNumber().IsMatch(new string((p ?? "").Where(char.IsAsciiDigit).ToArray()))).WithMessage("Escribe el celular de 10 dígitos")
            .MaximumLength(30).WithMessage("Escribe el celular de 10 dígitos");
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Escribe el correo")
            .Must(e => ResidentEmail.Pattern().IsMatch(e!.Trim())).WithMessage(ResidentEmail.Invalid)
            .MaximumLength(254).WithMessage("Usa máximo 254 caracteres");
        When(x => x.Role == StaffRole.Guard, () => RuleFor(x => x.SecurityCompany)
            .NotEmpty().WithMessage("Escribe la empresa de seguridad").MaximumLength(120).WithMessage("Usa máximo 120 caracteres"));
        RuleFor(x => x.DataAuthorized).Equal(true).WithMessage("Confirma que la persona autorizó");
    }

    /// <summary>10 dígitos, con o sin el indicativo 57.</summary>
    [GeneratedRegex(@"^(57)?\d{10}$")]
    private static partial Regex MobileNumber();
}

public sealed class CreateStaffHandler(
    IResidentialRepository repo, IStaffRepository staff, IIdentityService identity, ICurrentUser user, TimeProvider clock, ILogger<CreateStaffHandler> log)
    : IRequestHandler<CreateStaffCommand, Result<StaffAccessDto>>
{
    public async Task<Result<StaffAccessDto>> Handle(CreateStaffCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<StaffAccessDto>(loaded.Error!);

        var role = request.Role!.Value;
        var email = ResidentRules.NormalEmail(request.Email!);
        var document = request.Document!.Trim();
        var rows = await staff.ListAsync(request.ComplexId, ct);
        if (rows.FirstOrDefault(r => string.Equals(r.Email, email, StringComparison.OrdinalIgnoreCase)) is { } same)
            throw StaffErrors.Field("email", same.Active ? $"Ya es usuario de este conjunto: {same.FullName}" : $"{same.FullName} está dado de baja. Reactívalo desde Usuarios");
        var key = ResidentRules.PersonKey(document);
        if (rows.FirstOrDefault(r => r.Active && r.Profile?.Document is { } d && ResidentRules.PersonKey(d) == key) is { } repeated)
            throw StaffErrors.Field("document", $"Ya es usuario de este conjunto: {repeated.FullName}");

        var now = clock.GetUtcNow();
        if (await identity.FindByEmailAsync(email, ct) is { } existing)
        {
            // Un correo es una sola cuenta (E00): quien ya administra otro conjunto suma este y sigue con su contraseña.
            if (role != StaffRole.Admin || existing is not { Role: Roles.Admin, IsActive: true })
                throw StaffErrors.Field("email", "Ese correo ya tiene una cuenta en Rexi. Usa otro");
            await staff.LinkAdminAsync(request.ComplexId, existing.Id, ct);
            log.LogInformation("Usuario {UserId} agregado a la administración de {ComplexId} por {ActorId}", existing.Id, request.ComplexId, user.UserId);
            return Result.Success(new StaffAccessDto(await StaffHelp.DtoAsync(staff, request.ComplexId, existing.Id, now, user, ct), null, null));
        }

        var password = StaffRules.NewPassword();
        var pin = role == StaffRole.Guard ? StaffRules.NewPin() : null;
        var id = await staff.CreateAsync(
            new NewStaff(request.ComplexId, role, request.Name!.Trim(), email, document, request.Phone!.Trim(),
                role == StaffRole.Guard ? request.SecurityCompany!.Trim() : null, now, user.UserId),
            password, pin, now.AddDays(StaffRules.TemporaryDays), ct) ?? throw StaffErrors.Field("email", "No se puede usar ese correo. Prueba con otro");
        log.LogInformation("Usuario {UserId} ({Role}) creado en {ComplexId} por {ActorId}", id, role, request.ComplexId, user.UserId);
        return Result.Success(new StaffAccessDto(await StaffHelp.DtoAsync(staff, request.ComplexId, id, now, user, ct), password, pin));
    }
}

internal static class StaffHelp
{
    public static async Task<StaffUserDto> DtoAsync(IStaffRepository staff, Guid complexId, Guid id, DateTimeOffset now, ICurrentUser user, CancellationToken ct) =>
        StaffUserDto.From((await staff.ListAsync(complexId, ct)).Single(r => r.Id == id), now, user.UserId);
}

/// <summary>Qué se restablece.</summary>
public enum StaffSecret
{
    Password,
    Pin,
}

/// <summary>Contraseña o PIN temporal nuevo. El actual deja de servir, se cierran sus sesiones y se quita el bloqueo por intentos.</summary>
public sealed record ResetStaffAccessCommand(Guid ComplexId, Guid UserId, StaffSecret Secret) : IRequest<Result<StaffAccessDto>>;

public sealed class ResetStaffAccessHandler(
    IResidentialRepository repo, IStaffRepository staff, IGateShiftRepository shifts, IRefreshTokenStore sessions, ICurrentUser user, TimeProvider clock, ILogger<ResetStaffAccessHandler> log)
    : IRequestHandler<ResetStaffAccessCommand, Result<StaffAccessDto>>
{
    public async Task<Result<StaffAccessDto>> Handle(ResetStaffAccessCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<StaffAccessDto>(loaded.Error!);
        if ((await staff.ListAsync(request.ComplexId, ct)).FirstOrDefault(r => r.Id == request.UserId) is not { } row) return Result.Failure<StaffAccessDto>(StaffErrors.NotFound);
        if (!row.Active) return Result.Failure<StaffAccessDto>(StaffErrors.Deactivated);
        if (row.Id == user.UserId) return Result.Failure<StaffAccessDto>(StaffErrors.YourPassword);

        var now = clock.GetUtcNow();
        var expires = now.AddDays(StaffRules.TemporaryDays);
        string? password = null, pin = null;
        if (request.Secret == StaffSecret.Pin)
        {
            if (row.Role != StaffRole.Guard) return Result.Failure<StaffAccessDto>(StaffErrors.NoPin);
            await staff.ResetPinAsync(request.ComplexId, row.Id, pin = StaffRules.NewPin(), expires, ct);
        }
        else
        {
            // Con la contraseña de una cuenta compartida se entraría a conjuntos que quien pregunta no administra.
            if (user.Role != Roles.SuperAdmin)
                foreach (var other in await staff.ComplexesOfAsync(row.Id, ct))
                    if (user.UserId is not { } me || !await repo.IsManagerAsync(other, me, ct)) return Result.Failure<StaffAccessDto>(StaffErrors.SharedAccount);
            await staff.ResetPasswordAsync(row.Id, password = StaffRules.NewPassword(), expires, ct);
        }
        await sessions.RevokeAllAsync(row.Id, ct);
        await shifts.CloseAllOfAsync(row.Id, ShiftClosure.AccessReset, now, ct);
        log.LogInformation("{Secret} de {UserId} restablecido en {ComplexId} por {ActorId}", request.Secret, row.Id, request.ComplexId, user.UserId);
        return Result.Success(new StaffAccessDto(await StaffHelp.DtoAsync(staff, request.ComplexId, row.Id, now, user, ct), password, pin));
    }
}

/// <summary>Da de baja o reactiva. Lo que la persona registró se conserva.</summary>
public sealed record SetStaffActiveCommand(Guid ComplexId, Guid UserId, bool Active) : IRequest<Result<StaffUserDto>>;

public sealed class SetStaffActiveHandler(
    IResidentialRepository repo, IStaffRepository staff, IGateShiftRepository shifts, IRefreshTokenStore sessions, ICurrentUser user, TimeProvider clock, ILogger<SetStaffActiveHandler> log)
    : IRequestHandler<SetStaffActiveCommand, Result<StaffUserDto>>
{
    public async Task<Result<StaffUserDto>> Handle(SetStaffActiveCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<StaffUserDto>(loaded.Error!);
        var rows = await staff.ListAsync(request.ComplexId, ct);
        if (rows.FirstOrDefault(r => r.Id == request.UserId) is not { } row) return Result.Failure<StaffUserDto>(StaffErrors.NotFound);

        var now = clock.GetUtcNow();
        if (row.Active == request.Active) return Result.Success(StaffUserDto.From(row, now, user.UserId));
        if (request.Active)
        {
            await staff.ActivateAsync(request.ComplexId, row.Id, row.Role, ct);
        }
        else
        {
            if (row.Id == user.UserId) return Result.Failure<StaffUserDto>(StaffErrors.Yourself);
            if (row.Role == StaffRole.Admin && rows.Count(r => r.Role == StaffRole.Admin && r.Active) == 1) return Result.Failure<StaffUserDto>(StaffErrors.LastAdmin);
            await staff.DeactivateAsync(request.ComplexId, row.Id, row.Role, now, ct);
            await sessions.RevokeAllAsync(row.Id, ct);
            await shifts.CloseAllOfAsync(row.Id, ShiftClosure.Deactivated, now, ct);
        }
        log.LogInformation("Usuario {UserId} de {ComplexId}: activo={Active}, por {ActorId}", row.Id, request.ComplexId, request.Active, user.UserId);
        return Result.Success(await StaffHelp.DtoAsync(staff, request.ComplexId, row.Id, now, user, ct));
    }
}
