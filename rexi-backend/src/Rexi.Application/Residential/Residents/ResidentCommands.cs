using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential.Residents;

internal static partial class ResidentEmail
{
    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    public static partial Regex Pattern();

    public const string Invalid = "Revisa el correo. Le falta algo, como nombre@correo.com";
}

/// <summary>
/// CU-1.06.02: registra al propietario con sus unidades y le envía la invitación (enlace de 7 días).
/// Sin correo queda «Sin cuenta». Si el correo ya es de un residente del conjunto, las unidades se agregan a esa cuenta.
/// Una unidad con propietario lo deja como copropietario. Idempotente por <see cref="RequestId"/>.
/// </summary>
public sealed record CreateOwnerCommand(
    Guid ComplexId, Guid? RequestId, string? Name, string? Document, string? Phone, string? Email, bool NoEmail,
    IReadOnlyList<Guid>? UnitIds, bool LivesInUnit) : IRequest<Result<CreateOwnerResultDto>>;

public sealed class CreateOwnerValidator : AbstractValidator<CreateOwnerCommand>
{
    public CreateOwnerValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Escribe el nombre completo").MaximumLength(120);
        RuleFor(x => x.Document).NotEmpty().WithMessage("Escribe el documento").MaximumLength(30);
        RuleFor(x => x.Phone).NotEmpty().WithMessage("Escribe el celular").MaximumLength(30);
        When(x => !x.NoEmail, () => RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Escribe el correo o marca que no tiene")
            .Must(e => ResidentEmail.Pattern().IsMatch(e!.Trim())).WithMessage(ResidentEmail.Invalid)
            .MaximumLength(254));
        RuleFor(x => x.UnitIds).Must(u => u is { Count: > 0 }).WithMessage("Elige al menos una unidad");
    }
}

public sealed class CreateOwnerHandler(IResidentialRepository repo, IResidentRepository residents, IInvitationSender sender, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CreateOwnerCommand, Result<CreateOwnerResultDto>>
{
    public async Task<Result<CreateOwnerResultDto>> Handle(CreateOwnerCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<CreateOwnerResultDto>(loaded.Error!);
        var labels = ResidentText.Labels(await residents.UnitsAsync(request.ComplexId, ct));

        // Reintento con la misma llave: devuelve lo que ya se creó, sin otra invitación.
        if (request.RequestId is { } key && (await residents.ByRequestAsync(request.ComplexId, key, ct)) is { Count: > 0 } done)
        {
            var first = done[0];
            return Result.Success(new CreateOwnerResultDto(
                first.Account == ResidentAccount.NoAccount ? CreateOwnerOutcome.NoAccount : CreateOwnerOutcome.Invited,
                first.Id, done.Select(r => labels[r.UnitId]).ToList(), first.Email));
        }

        var unitIds = request.UnitIds!.Distinct().ToList();
        if (unitIds.Any(u => !labels.ContainsKey(u))) return Result.Failure<CreateOwnerResultDto>(ResidentErrors.UnitNotFound);
        var now = clock.GetUtcNow();
        var all = await residents.ListAsync(request.ComplexId, ct);
        var email = request.NoEmail ? null : ResidentRules.NormalEmail(request.Email!);

        // El correo ya es de alguien del conjunto: una sola cuenta con todas sus unidades.
        if (email is not null && all.OrderBy(r => r.CreatedAt).FirstOrDefault(r => r.Email == email && r.Account != ResidentAccount.Retired) is { } existing)
        {
            var held = all.Where(r => r.Email == email && r.Relation == ResidentRelation.Owner && r.Account != ResidentAccount.Retired).Select(r => r.UnitId).ToHashSet();
            var added = new List<string>();
            foreach (var unitId in unitIds.Where(u => !held.Contains(u)))
            {
                residents.Add(new Resident
                {
                    ComplexId = request.ComplexId, UnitId = unitId, Relation = ResidentRelation.Owner,
                    FullName = existing.FullName, Document = existing.Document, Phone = existing.Phone, Email = existing.Email,
                    LivesInUnit = request.LivesInUnit, UserId = existing.UserId, Account = existing.Account, AccountAt = existing.AccountAt,
                    NoAccountReason = existing.NoAccountReason, InviteTokenHash = existing.InviteTokenHash, InviteExpiresAt = existing.InviteExpiresAt,
                    RequestId = request.RequestId, CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId, UpdatedBy = user.UserId,
                });
                if (existing.Account == ResidentAccount.Active && existing.UserId is { } account)
                    await residents.LinkAsync(request.ComplexId, unitId, account, ResidentRelation.Owner, ct);
                added.Add(labels[unitId]);
            }
            await residents.SaveChangesAsync(ct);
            return Result.Success(new CreateOwnerResultDto(CreateOwnerOutcome.Added, existing.Id, added, existing.Email));
        }

        var token = email is null ? default : ResidentRules.NewToken();
        var expires = now.AddDays(ResidentRules.InviteDays);
        var created = unitIds.Select(unitId => new Resident
        {
            ComplexId = request.ComplexId, UnitId = unitId, Relation = ResidentRelation.Owner,
            FullName = request.Name!.Trim(), Document = request.Document!.Trim(), Phone = request.Phone!.Trim(), Email = email,
            LivesInUnit = request.LivesInUnit,
            Account = email is null ? ResidentAccount.NoAccount : ResidentAccount.Invited, AccountAt = now,
            NoAccountReason = email is null ? NoAccountReason.NoEmail : null,
            InviteTokenHash = token.Hash, InviteExpiresAt = email is null ? null : expires,
            RequestId = request.RequestId, CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId, UpdatedBy = user.UserId,
        }).ToList();
        foreach (var r in created) residents.Add(r);
        await residents.SaveChangesAsync(ct);
        if (email is not null) await sender.SendAsync(email, created[0].FullName, token.Token, expires, ct);
        return Result.Success(new CreateOwnerResultDto(
            email is null ? CreateOwnerOutcome.NoAccount : CreateOwnerOutcome.Invited, created[0].Id, created.Select(r => labels[r.UnitId]).ToList(), email));
    }
}

internal static class Invitations
{
    /// <summary>Filas de la misma persona que aún no activa: todas reciben el mismo enlace nuevo y el anterior deja de servir.</summary>
    public static async Task<InvitationSentDto> ReissueAsync(
        Resident r, string email, IResidentRepository residents, IInvitationSender sender, Guid? by, DateTimeOffset now, CancellationToken ct)
    {
        var key = ResidentRules.PersonKey(r.Document);
        var rows = (await residents.ListAsync(r.ComplexId, ct))
            .Where(x => x.Id == r.Id || (ResidentRules.PersonKey(x.Document) == key && x.Account is ResidentAccount.Invited or ResidentAccount.NoAccount))
            .Select(x => x.Id).ToHashSet();
        var (token, hash) = ResidentRules.NewToken();
        var expires = now.AddDays(ResidentRules.InviteDays);
        foreach (var id in rows)
        {
            var x = id == r.Id ? r : (await residents.GetAsync(id, ct))!;
            x.Email = email;
            x.Account = ResidentAccount.Invited;
            x.AccountAt = now;
            x.NoAccountReason = null;
            x.InviteTokenHash = hash;
            x.InviteExpiresAt = expires;
            x.UpdatedAt = now;
            x.UpdatedBy = by;
        }
        await residents.SaveChangesAsync(ct);
        await sender.SendAsync(email, r.FullName, token, expires, ct);
        return new InvitationSentDto(email, expires);
    }
}

/// <summary>
/// CU-1.06.03: «Reenviar invitación» o «Enviar enlace nuevo». También a quien no aceptó la autorización
/// (*Supuesto* del prototipo: al mismo correo). El enlace anterior deja de servir.
/// </summary>
public sealed record ResendInvitationCommand(Guid ComplexId, Guid Id) : IRequest<Result<InvitationSentDto>>;

public sealed class ResendInvitationHandler(IResidentialRepository repo, IResidentRepository residents, IInvitationSender sender, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ResendInvitationCommand, Result<InvitationSentDto>>
{
    public async Task<Result<InvitationSentDto>> Handle(ResendInvitationCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<InvitationSentDto>(loaded.Error!);
        var r = await residents.GetAsync(request.Id, ct);
        if (r is null || r.ComplexId != request.ComplexId) return Result.Failure<InvitationSentDto>(ResidentErrors.NotFound);
        if (r.Email is null || r.Account is not (ResidentAccount.Invited or ResidentAccount.NoAccount))
            return Result.Failure<InvitationSentDto>(ResidentErrors.CannotInvite);
        return Result.Success(await Invitations.ReissueAsync(r, r.Email, residents, sender, user.UserId, clock.GetUtcNow(), ct));
    }
}

/// <summary>
/// CU-1.06.03: «Corregir el correo» (invitado o enlace vencido) o «Invitar por correo» (sin cuenta). Envía un enlace nuevo;
/// el anterior deja de servir. Un correo de otro residente del conjunto se rechaza.
/// </summary>
public sealed record ChangeResidentEmailCommand(Guid ComplexId, Guid Id, string? Email) : IRequest<Result<InvitationSentDto>>;

public sealed class ChangeResidentEmailValidator : AbstractValidator<ChangeResidentEmailCommand>
{
    public ChangeResidentEmailValidator()
    {
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Escribe el correo")
            .Must(e => ResidentEmail.Pattern().IsMatch(e!.Trim())).WithMessage(ResidentEmail.Invalid)
            .MaximumLength(254);
    }
}

public sealed class ChangeResidentEmailHandler(IResidentialRepository repo, IResidentRepository residents, IInvitationSender sender, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ChangeResidentEmailCommand, Result<InvitationSentDto>>
{
    public async Task<Result<InvitationSentDto>> Handle(ChangeResidentEmailCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<InvitationSentDto>(loaded.Error!);
        var r = await residents.GetAsync(request.Id, ct);
        if (r is null || r.ComplexId != request.ComplexId) return Result.Failure<InvitationSentDto>(ResidentErrors.NotFound);
        if (r.Account is not (ResidentAccount.Invited or ResidentAccount.NoAccount)) return Result.Failure<InvitationSentDto>(ResidentErrors.CannotInvite);

        var email = ResidentRules.NormalEmail(request.Email!);
        var key = ResidentRules.PersonKey(r.Document);
        var all = await residents.ListAsync(r.ComplexId, ct);
        if (all.OrderBy(x => x.CreatedAt).FirstOrDefault(x => x.Email == email && x.Account != ResidentAccount.Retired && ResidentRules.PersonKey(x.Document) != key) is { } other)
        {
            var labels = ResidentText.Labels(await residents.UnitsAsync(r.ComplexId, ct));
            return Result.Failure<InvitationSentDto>(ResidentErrors.EmailTaken(other.FullName, labels.GetValueOrDefault(other.UnitId, "")));
        }
        return Result.Success(await Invitations.ReissueAsync(r, email, residents, sender, user.UserId, clock.GetUtcNow(), ct));
    }
}
