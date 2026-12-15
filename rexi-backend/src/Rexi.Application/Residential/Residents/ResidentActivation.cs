using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Auth;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Enums;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential.Residents;

public enum InvitationStatus
{
    Valid,
    Expired,
    Used,
}

/// <summary>Lo que ve el residente al abrir su enlace (C0), sin sesión.</summary>
public sealed record InvitationDto(
    InvitationStatus Status, string Name, string Complex, string ComplexNit, string Unit, ResidentRelation Relation,
    string Email, string MaskedEmail, bool HasAccount);

public sealed record ActivatedDto(string Email);
public sealed record RenewedDto(string MaskedEmail);

public static class InvitationErrors
{
    /// <summary>Enlace que no existe o fue reemplazado (texto escrito con la guía de UX writing; el prototipo no lo trae).</summary>
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Este enlace ya no sirve. Pídele uno nuevo a la administración.");
    public static readonly Error Expired = new(ErrorKind.Conflict, "Este enlace venció");
    public static readonly Error Used = new(ErrorKind.Conflict, "Tu cuenta ya está activa");
    public static readonly Error HasAccount = new(ErrorKind.Conflict, "Ya tienes cuenta con este correo. Ingresa para agregar la unidad.");
    public static readonly Error NoAccount = new(ErrorKind.Conflict, "No encontramos una cuenta con este correo.");
    public static readonly Error NotExpired = new(ErrorKind.Conflict, "Tu enlace sigue vigente. Revisa tu correo.");
    public static readonly Error WrongPassword = new(ErrorKind.Validation, "La contraseña no coincide. Revísala o recupera tu contraseña.", null,
        new Dictionary<string, object?> { ["errors"] = new Dictionary<string, string[]> { ["password"] = ["La contraseña no coincide. Revísala o recupera tu contraseña."] } });
}

internal static class InvitationLoader
{
    /// <summary>Correo a medias para pantallas sin sesión: c***@example.com.</summary>
    public static string Mask(string email)
    {
        var at = email.IndexOf('@');
        return at <= 0 ? email : $"{email[0]}***{email[at..]}";
    }

    public static async Task<Result<(IReadOnlyList<Resident> Rows, InvitationStatus Status)>> LoadAsync(IResidentRepository residents, string token, DateTimeOffset now, CancellationToken ct)
    {
        var rows = string.IsNullOrWhiteSpace(token) ? [] : await residents.ByTokenHashAsync(ResidentRules.Hash(token.Trim()), ct);
        var live = rows.Where(r => r.Account != ResidentAccount.Retired && r.Email is not null).ToList();
        if (live.Count == 0) return Result.Failure<(IReadOnlyList<Resident>, InvitationStatus)>(InvitationErrors.NotFound);
        // Supuesto del prototipo: un enlace sirve una sola vez. Si la cuenta ya está activa, se ingresa.
        var status = live.Any(r => r.Account == ResidentAccount.Active) ? InvitationStatus.Used
            : live[0].InviteExpiresAt is { } end && end < now ? InvitationStatus.Expired
            : InvitationStatus.Valid;
        return Result.Success<(IReadOnlyList<Resident>, InvitationStatus)>((live, status));
    }

    public static Error? Guard(InvitationStatus status) => status switch
    {
        InvitationStatus.Expired => InvitationErrors.Expired,
        InvitationStatus.Used => InvitationErrors.Used,
        _ => null,
    };
}

/// <summary>CU-1.06.04: abre el enlace. Dice si está vigente, vencido o ya usado, y si el correo ya tiene cuenta.</summary>
public sealed record GetInvitationQuery(string Token) : IRequest<Result<InvitationDto>>;

public sealed class GetInvitationHandler(IResidentRepository residents, IResidentialRepository repo, IIdentityService identity, TimeProvider clock)
    : IRequestHandler<GetInvitationQuery, Result<InvitationDto>>
{
    public async Task<Result<InvitationDto>> Handle(GetInvitationQuery request, CancellationToken ct)
    {
        var loaded = await InvitationLoader.LoadAsync(residents, request.Token, clock.GetUtcNow(), ct);
        if (loaded.IsFailure) return Result.Failure<InvitationDto>(loaded.Error!);
        var (rows, status) = loaded.Value;
        var r = rows[0];
        var complex = await repo.GetComplexAsync(r.ComplexId, ct);
        var labels = ResidentText.Labels(await residents.UnitsAsync(r.ComplexId, ct));
        var email = r.Email!;
        var hasAccount = status == InvitationStatus.Valid && await identity.FindByEmailAsync(email, ct) is not null;
        return Result.Success(new InvitationDto(
            status, r.FullName, (complex?.Name ?? "").Replace("Conjunto Residencial ", ""), complex?.Nit ?? "",
            // Las unidades de una misma invitación se crean a la vez: se muestra la primera en orden, no la que salga de la base.
            rows.Select(x => labels.GetValueOrDefault(x.UnitId, "")).Order(StringComparer.Ordinal).First(), r.Relation, email, InvitationLoader.Mask(email), hasAccount));
    }
}

/// <summary>
/// CU-1.06.04: activa la cuenta con la autorización de datos (queda la fecha y la hora) y una contraseña de 8 caracteres.
/// Crea la cuenta y el vínculo con cada unidad de la invitación.
/// </summary>
public sealed record ActivateInvitationCommand(string Token, bool AcceptsData, string? Password) : IRequest<Result<ActivatedDto>>;

public sealed class ActivateInvitationValidator : AbstractValidator<ActivateInvitationCommand>
{
    public ActivateInvitationValidator()
    {
        RuleFor(x => x.AcceptsData).Equal(true).WithMessage("Para crear tu cuenta necesitas autorizar el uso de tus datos");
        RuleFor(x => x.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage($"Usa al menos {PasswordRules.MinLength} caracteres")
            .MinimumLength(PasswordRules.MinLength).WithMessage($"Usa al menos {PasswordRules.MinLength} caracteres")
            .MaximumLength(128);
    }
}

public sealed class ActivateInvitationHandler(IResidentRepository residents, IIdentityService identity, TimeProvider clock, ILogger<ActivateInvitationHandler> logger)
    : IRequestHandler<ActivateInvitationCommand, Result<ActivatedDto>>
{
    public async Task<Result<ActivatedDto>> Handle(ActivateInvitationCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var loaded = await InvitationLoader.LoadAsync(residents, request.Token, now, ct);
        if (loaded.IsFailure) return Result.Failure<ActivatedDto>(loaded.Error!);
        var (rows, status) = loaded.Value;
        if (InvitationLoader.Guard(status) is { } blocked) return Result.Failure<ActivatedDto>(blocked);
        var first = rows[0];
        var email = first.Email!;
        if (await identity.FindByEmailAsync(email, ct) is not null) return Result.Failure<ActivatedDto>(InvitationErrors.HasAccount);

        var role = first.Relation == ResidentRelation.Owner ? Roles.Owner : Roles.Tenant;
        var (userId, errors) = await identity.CreateUserAsync(email, first.FullName, role, first.ComplexId, request.Password!, ct);
        if (userId is null)
        {
            logger.LogWarning("No se creó la cuenta al activar: {Errors}", string.Join(", ", errors));
            return Result.Failure<ActivatedDto>(new Error(ErrorKind.Validation, $"Usa al menos {PasswordRules.MinLength} caracteres"));
        }
        await LinkAsync(rows, userId.Value, residents, now, consent: true, ct);
        return Result.Success(new ActivatedDto(email));
    }

    internal static async Task LinkAsync(IReadOnlyList<Resident> rows, Guid userId, IResidentRepository residents, DateTimeOffset now, bool consent, CancellationToken ct)
    {
        foreach (var r in rows)
        {
            var x = (await residents.GetAsync(r.Id, ct))!;
            x.UserId = userId;
            x.Account = ResidentAccount.Active;
            x.AccountAt = now;
            x.NoAccountReason = null;
            if (consent) x.DataConsentAt = now;
            x.UpdatedAt = now;
            x.UpdatedBy = userId;
            await residents.LinkAsync(x.ComplexId, x.UnitId, userId, x.Relation, ct);
        }
        await residents.SaveChangesAsync(ct);
    }
}

/// <summary>M01: el correo ya tiene cuenta. Con su contraseña, las unidades de la invitación se agregan a esa cuenta.</summary>
public sealed record AddInvitedUnitCommand(string Token, string? Password) : IRequest<Result<ActivatedDto>>;

public sealed class AddInvitedUnitValidator : AbstractValidator<AddInvitedUnitCommand>
{
    public AddInvitedUnitValidator() => RuleFor(x => x.Password).NotEmpty().WithMessage("Escribe tu contraseña");
}

public sealed class AddInvitedUnitHandler(IResidentRepository residents, IIdentityService identity, TimeProvider clock)
    : IRequestHandler<AddInvitedUnitCommand, Result<ActivatedDto>>
{
    public async Task<Result<ActivatedDto>> Handle(AddInvitedUnitCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var loaded = await InvitationLoader.LoadAsync(residents, request.Token, now, ct);
        if (loaded.IsFailure) return Result.Failure<ActivatedDto>(loaded.Error!);
        var (rows, status) = loaded.Value;
        if (InvitationLoader.Guard(status) is { } blocked) return Result.Failure<ActivatedDto>(blocked);
        var email = rows[0].Email!;
        var user = await identity.FindByEmailAsync(email, ct);
        if (user is null) return Result.Failure<ActivatedDto>(InvitationErrors.NoAccount);
        var check = await identity.CheckPasswordAsync(user.Id, request.Password!, ct);
        if (check == PasswordCheck.LockedOut) return Result.Failure<ActivatedDto>(AuthErrors.LockedOut);
        if (check != PasswordCheck.Success) return Result.Failure<ActivatedDto>(InvitationErrors.WrongPassword);
        // *Supuesto:* la autorización de datos ya la dio al activar esa cuenta.
        await ActivateInvitationHandler.LinkAsync(rows, user.Id, residents, now, consent: false, ct);
        return Result.Success(new ActivatedDto(email));
    }
}

/// <summary>Enlace vencido: pide uno nuevo desde la misma pantalla y se avisa a la administradora.</summary>
public sealed record RenewInvitationCommand(string Token) : IRequest<Result<RenewedDto>>;

public sealed class RenewInvitationHandler(IResidentRepository residents, IInvitationSender sender, TimeProvider clock, ILogger<RenewInvitationHandler> logger)
    : IRequestHandler<RenewInvitationCommand, Result<RenewedDto>>
{
    public async Task<Result<RenewedDto>> Handle(RenewInvitationCommand request, CancellationToken ct)
    {
        var loaded = await InvitationLoader.LoadAsync(residents, request.Token, clock.GetUtcNow(), ct);
        if (loaded.IsFailure) return Result.Failure<RenewedDto>(loaded.Error!);
        var (rows, status) = loaded.Value;
        if (status == InvitationStatus.Used) return Result.Failure<RenewedDto>(InvitationErrors.Used);
        if (status != InvitationStatus.Expired) return Result.Failure<RenewedDto>(InvitationErrors.NotExpired);
        var r = (await residents.GetAsync(rows[0].Id, ct))!;
        await Invitations.ReissueAsync(r, r.Email!, residents, sender, null, clock.GetUtcNow(), ct);
        // *Dato pendiente:* el aviso a la administradora por la app; por ahora queda en el log.
        logger.LogInformation("Aviso a la administración: el residente {ResidentId} pidió un enlace nuevo", r.Id);
        return Result.Success(new RenewedDto(InvitationLoader.Mask(r.Email!)));
    }
}

/// <summary>«Mis datos están mal»: avisa a la administración y deja seguir.</summary>
public sealed record ReportInvitationDataCommand(string Token) : IRequest<Result>;

public sealed class ReportInvitationDataHandler(IResidentRepository residents, TimeProvider clock, ILogger<ReportInvitationDataHandler> logger)
    : IRequestHandler<ReportInvitationDataCommand, Result>
{
    public async Task<Result> Handle(ReportInvitationDataCommand request, CancellationToken ct)
    {
        var loaded = await InvitationLoader.LoadAsync(residents, request.Token, clock.GetUtcNow(), ct);
        if (loaded.IsFailure) return Result.Failure(loaded.Error!);
        // *Dato pendiente:* el aviso a la administradora por la app; por ahora queda en el log.
        logger.LogInformation("Aviso a la administración: el residente {ResidentId} dice que sus datos están mal", loaded.Value.Rows[0].Id);
        return Result.Success();
    }
}

/// <summary>
/// «No autorizo»: no se crea la cuenta y queda «Sin cuenta» por no aceptar la autorización. Portería lo atiende por su documento.
/// El enlace sirve hasta que venza.
/// </summary>
public sealed record DeclineInvitationCommand(string Token) : IRequest<Result>;

public sealed class DeclineInvitationHandler(IResidentRepository residents, TimeProvider clock)
    : IRequestHandler<DeclineInvitationCommand, Result>
{
    public async Task<Result> Handle(DeclineInvitationCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var loaded = await InvitationLoader.LoadAsync(residents, request.Token, now, ct);
        if (loaded.IsFailure) return Result.Failure(loaded.Error!);
        var (rows, status) = loaded.Value;
        if (InvitationLoader.Guard(status) is { } blocked) return Result.Failure(blocked);
        foreach (var r in rows)
        {
            var x = (await residents.GetAsync(r.Id, ct))!;
            x.Account = ResidentAccount.NoAccount;
            x.NoAccountReason = NoAccountReason.DeclinedConsent;
            x.AccountAt = now;
            x.UpdatedAt = now;
        }
        await residents.SaveChangesAsync(ct);
        return Result.Success();
    }
}
