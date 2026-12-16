using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Bookings;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Domain.Bookings;
using Rexi.Domain.Residential;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Residential.Residents;

public sealed record HomeUnitDto(Guid Id, string Label);
public sealed record FamilyMemberDto(Guid Id, string Name, string Document);
public sealed record HomeTenantDto(Guid Id, string Name, string Email, DateOnly? ContractStart, DateOnly? ContractEnd, bool Activated);

public enum HomeStep
{
    Vehicle,
    Family,
    Tenant,
}

/// <summary>Primer paso del inicio (CU-1.06.06) y si ya está hecho.</summary>
public sealed record HomeStepDto(HomeStep Step, bool Done);

/// <summary>C6 Mi hogar y los primeros pasos de C1 para una unidad del residente.</summary>
public sealed record MyHomeDto(
    Guid UnitId, string Unit, IReadOnlyList<HomeUnitDto> Units, string Name, ResidentRelation Relation, bool LivesInUnit,
    DateOnly? ContractEnd, IReadOnlyList<FamilyMemberDto> Family, HomeTenantDto? Tenant, IReadOnlyList<HomeStepDto> Steps);

public enum TenantInviteOutcome
{
    Invited,
    Added,
}

public sealed record TenantInvitedDto(TenantInviteOutcome Outcome, Guid ResidentId, string Name, string Email);

public static class HomeErrors
{
    public static readonly Error NoHome = new(ErrorKind.Forbidden, "Tu cuenta no tiene una unidad activa.");
    public static readonly Error OnlyOwner = new(ErrorKind.Forbidden, "Solo el propietario invita arrendatarios");
    public static readonly Error OnlyLiving = new(ErrorKind.Forbidden, "Solo quien vive en la unidad agrega a su núcleo familiar");
    public static readonly Error TenantExists = new(ErrorKind.Conflict, "Tu unidad ya tiene arrendatario. Para invitar a otro, primero retíralo en Mi hogar.");
    public static readonly Error NoTenant = new(ErrorKind.NotFound, "Tu unidad no tiene arrendatario");
    public static readonly Error MemberNotFound = new(ErrorKind.NotFound, "Esta persona ya no está en tu hogar");
    public static readonly Error NothingToResend = new(ErrorKind.Conflict, "Tu arrendatario ya activó su cuenta. No hay invitación que enviar.");
}

/// <summary>Contrato del arrendatario (F6): aviso 7 días antes y 3 días de gracia después del fin.</summary>
public static class TenantContract
{
    public const int NoticeDays = 7;
    public const int GraceDays = 3;

    /// <summary>Hay arrendatario vigente: invitado, activo o sin cuenta, pero no retirado.</summary>
    public static bool Current(Resident r) => r.Relation == ResidentRelation.Tenant && r.Account != ResidentAccount.Retired;

    private static readonly string[] Months = ["Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"];

    /// <summary>«15 Dic», como <c>fechaCorta</c> del frontend.</summary>
    public static string Short(DateOnly d) => $"{d.Day} {Months[d.Month - 1]}";
}

internal static class MyHomeAccess
{
    /// <summary>La fila del residente en la unidad pedida, o en la primera de sus unidades.</summary>
    public static async Task<(Resident? Me, IReadOnlyList<Resident> Mine)> LoadAsync(IResidentRepository residents, ICurrentUser user, Guid? unitId, CancellationToken ct)
    {
        if (user.UserId is not { } uid) return (null, []);
        var mine = await residents.OfUserAsync(uid, ct);
        var me = unitId is { } u ? mine.FirstOrDefault(r => r.UnitId == u) : mine.OrderBy(r => r.Relation).ThenBy(r => r.CreatedAt).FirstOrDefault();
        return (me, mine);
    }

    /// <summary>Arrendatario vigente de la unidad, el más reciente.</summary>
    public static async Task<Resident?> TenantAsync(IResidentRepository residents, Resident owner, CancellationToken ct) =>
        (await residents.ListAsync(owner.ComplexId, ct))
            .Where(r => r.UnitId == owner.UnitId && TenantContract.Current(r)).OrderByDescending(r => r.CreatedAt).FirstOrDefault();
}

/// <summary>C6 Mi hogar (CU-1.06.07 a .10) y primeros pasos de C1 (CU-1.06.06).</summary>
public sealed record GetMyHomeQuery(Guid? UnitId) : IRequest<Result<MyHomeDto>>;

public sealed class GetMyHomeHandler(IResidentRepository residents, ICurrentUser user)
    : IRequestHandler<GetMyHomeQuery, Result<MyHomeDto>>
{
    public async Task<Result<MyHomeDto>> Handle(GetMyHomeQuery request, CancellationToken ct)
    {
        var (me, mine) = await MyHomeAccess.LoadAsync(residents, user, request.UnitId, ct);
        if (me is null) return Result.Failure<MyHomeDto>(HomeErrors.NoHome);
        var labels = ResidentText.Labels(await residents.UnitsAsync(me.ComplexId, ct));
        var units = mine.Select(r => new HomeUnitDto(r.UnitId, labels.GetValueOrDefault(r.UnitId, ""))).DistinctBy(u => u.Id)
            .OrderBy(u => u.Label, StringComparer.Ordinal).ToList();
        var family = (await residents.FamilyAsync(me.UnitId, ct)).Select(m => new FamilyMemberDto(m.Id, m.FullName, m.Document)).ToList();
        var isOwner = me.Relation == ResidentRelation.Owner;
        var tenant = isOwner ? await MyHomeAccess.TenantAsync(residents, me, ct) : null;
        var hasVehicle = (await residents.VehiclesAsync(me.UnitId, ct)).Any(v => v.Status != VehicleStatus.Deactivated);

        // Primeros pasos (F6, C5): quien vive registra su vehículo y su núcleo familiar; el propietario que no vive invita a su arrendatario.
        var steps = me.LivesInUnit
            ? new List<HomeStepDto> { new(HomeStep.Vehicle, hasVehicle), new(HomeStep.Family, family.Count > 0) }
            : isOwner ? [new(HomeStep.Tenant, tenant is not null)] : [];
        return Result.Success(new MyHomeDto(
            me.UnitId, labels.GetValueOrDefault(me.UnitId, ""), units, me.FullName, me.Relation, me.LivesInUnit,
            me.Relation == ResidentRelation.Tenant ? me.ContractEnd : null, family,
            tenant is null ? null : new HomeTenantDto(tenant.Id, tenant.FullName, tenant.Email ?? "", tenant.ContractStart, tenant.ContractEnd, tenant.Account == ResidentAccount.Active),
            steps));
    }
}

/// <summary>CU-1.06.07: agrega a alguien que vive en la unidad, sin cuenta, con su autorización.</summary>
public sealed record AddFamilyMemberCommand(Guid UnitId, string? Name, string? Document, bool Authorized) : IRequest<Result<FamilyMemberDto>>;

public sealed class AddFamilyMemberValidator : AbstractValidator<AddFamilyMemberCommand>
{
    public AddFamilyMemberValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Escribe el nombre completo").MaximumLength(120);
        RuleFor(x => x.Document).NotEmpty().WithMessage("Escribe el documento").MaximumLength(30);
        RuleFor(x => x.Authorized).Equal(true).WithMessage("Confirma que tienes su autorización");
    }
}

public sealed class AddFamilyMemberHandler(IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<AddFamilyMemberCommand, Result<FamilyMemberDto>>
{
    public async Task<Result<FamilyMemberDto>> Handle(AddFamilyMemberCommand request, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, request.UnitId, ct);
        if (me is null) return Result.Failure<FamilyMemberDto>(HomeErrors.NoHome);
        if (!me.LivesInUnit) return Result.Failure<FamilyMemberDto>(HomeErrors.OnlyLiving);
        var key = ResidentRules.PersonKey(request.Document!);
        if ((await residents.FamilyAsync(me.UnitId, ct)).Any(m => ResidentRules.PersonKey(m.Document) == key))
            return Result.Failure<FamilyMemberDto>(ResidentErrors.Field("document", "Esa persona ya está en tu hogar"));
        var now = clock.GetUtcNow();
        var m = new HouseholdMember
        {
            ComplexId = me.ComplexId, UnitId = me.UnitId, FullName = request.Name!.Trim(), Document = request.Document!.Trim(),
            AddedByUserId = user.UserId!.Value, ConsentAt = now, CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId, UpdatedBy = user.UserId,
        };
        residents.AddMember(m);
        await residents.SaveChangesAsync(ct);
        return Result.Success(new FamilyMemberDto(m.Id, m.FullName, m.Document));
    }
}

/// <summary>CU-1.06.07: quitar es una baja lógica; <c>Restore</c> la deshace.</summary>
public sealed record RemoveFamilyMemberCommand(Guid UnitId, Guid MemberId, bool Restore) : IRequest<Result>;

public sealed class RemoveFamilyMemberHandler(IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<RemoveFamilyMemberCommand, Result>
{
    public async Task<Result> Handle(RemoveFamilyMemberCommand request, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, request.UnitId, ct);
        if (me is null) return Result.Failure(HomeErrors.NoHome);
        if (!me.LivesInUnit) return Result.Failure(HomeErrors.OnlyLiving);
        var m = await residents.GetMemberAsync(request.MemberId, ct);
        if (m is null || m.UnitId != me.UnitId) return Result.Failure(HomeErrors.MemberNotFound);
        var now = clock.GetUtcNow();
        if (request.Restore)
        {
            if (m.RemovedAt is null) return Result.Success();
            var key = ResidentRules.PersonKey(m.Document);
            if ((await residents.FamilyAsync(me.UnitId, ct)).Any(x => ResidentRules.PersonKey(x.Document) == key))
                return Result.Failure(ResidentErrors.Field("document", "Esa persona ya está en tu hogar"));
            m.RemovedAt = null;
        }
        else
        {
            if (m.RemovedAt is not null) return Result.Success();
            m.RemovedAt = now;
        }
        m.UpdatedAt = now;
        m.UpdatedBy = user.UserId;
        await residents.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>
/// CU-1.06.08: el propietario invita a su arrendatario con las fechas del contrato. Tiene acceso de inmediato, sin aprobación;
/// si el correo ya tiene cuenta en el conjunto, la unidad se agrega a esa cuenta.
/// </summary>
public sealed record InviteTenantCommand(Guid UnitId, string? Name, string? Document, string? Email, DateOnly? Start, DateOnly? End)
    : IRequest<Result<TenantInvitedDto>>;

public sealed class InviteTenantValidator : AbstractValidator<InviteTenantCommand>
{
    public InviteTenantValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Escribe el nombre completo").MaximumLength(120);
        RuleFor(x => x.Document).NotEmpty().WithMessage("Escribe el documento").MaximumLength(30);
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Escribe el correo")
            .Must(e => ResidentEmail.Pattern().IsMatch(e!.Trim())).WithMessage(ResidentEmail.Invalid);
        RuleFor(x => x.Start).NotNull().WithMessage("Elige el inicio del contrato");
        RuleFor(x => x.End).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Elige el fin del contrato")
            .Must((x, end) => x.Start is null || end > x.Start).WithMessage("El fin tiene que ser después del inicio");
    }
}

public sealed class InviteTenantHandler(IResidentRepository residents, IInvitationSender sender, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<InviteTenantCommand, Result<TenantInvitedDto>>
{
    public async Task<Result<TenantInvitedDto>> Handle(InviteTenantCommand request, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, request.UnitId, ct);
        if (me is null) return Result.Failure<TenantInvitedDto>(HomeErrors.NoHome);
        if (me.Relation != ResidentRelation.Owner) return Result.Failure<TenantInvitedDto>(HomeErrors.OnlyOwner);
        var now = clock.GetUtcNow();
        if (request.End <= ColombiaDate.Of(now)) return Result.Failure<TenantInvitedDto>(ResidentErrors.Field("end", "El fin tiene que ser después de hoy"));
        // *Supuesto* del prototipo: un solo arrendatario vigente por unidad.
        if (await MyHomeAccess.TenantAsync(residents, me, ct) is not null) return Result.Failure<TenantInvitedDto>(HomeErrors.TenantExists);

        var email = ResidentRules.NormalEmail(request.Email!);
        var all = await residents.ListAsync(me.ComplexId, ct);
        if (all.Any(r => r.UnitId == me.UnitId && r.Email == email && r.Account != ResidentAccount.Retired))
            return Result.Failure<TenantInvitedDto>(ResidentErrors.Field("email", "Ese correo ya es de alguien de tu unidad"));
        var existing = all.OrderBy(r => r.CreatedAt).FirstOrDefault(r => r.Email == email && r.Account == ResidentAccount.Active && r.UserId is not null);

        var tenant = new Resident
        {
            ComplexId = me.ComplexId, UnitId = me.UnitId, Relation = ResidentRelation.Tenant,
            FullName = existing?.FullName ?? request.Name!.Trim(), Document = existing?.Document ?? request.Document!.Trim(),
            Phone = existing?.Phone ?? "", Email = email, LivesInUnit = true, AccountAt = now,
            ContractStart = request.Start, ContractEnd = request.End,
            CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId, UpdatedBy = user.UserId,
        };
        string? token = null;
        if (existing is not null)
        {
            tenant.UserId = existing.UserId;
            tenant.Account = ResidentAccount.Active;
            tenant.DataConsentAt = existing.DataConsentAt;
            await residents.LinkAsync(me.ComplexId, me.UnitId, existing.UserId!.Value, ResidentRelation.Tenant, ct);
        }
        else
        {
            (token, tenant.InviteTokenHash) = ResidentRules.NewToken();
            tenant.Account = ResidentAccount.Invited;
            tenant.InviteExpiresAt = now.AddDays(ResidentRules.InviteDays);
        }
        residents.Add(tenant);
        await residents.SaveChangesAsync(ct);
        if (token is not null) await sender.SendAsync(email, tenant.FullName, token, tenant.InviteExpiresAt!.Value, ct);
        return Result.Success(new TenantInvitedDto(existing is null ? TenantInviteOutcome.Invited : TenantInviteOutcome.Added, tenant.Id, tenant.FullName, email));
    }
}

/// <summary>¿El correo del arrendatario ya tiene cuenta en el conjunto? Para el aviso del formulario (CU-1.06.08).</summary>
public sealed record TenantEmailHasAccountQuery(Guid UnitId, string Email) : IRequest<Result<bool>>;

public sealed class TenantEmailHasAccountHandler(IResidentRepository residents, ICurrentUser user)
    : IRequestHandler<TenantEmailHasAccountQuery, Result<bool>>
{
    public async Task<Result<bool>> Handle(TenantEmailHasAccountQuery request, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, request.UnitId, ct);
        if (me is null) return Result.Failure<bool>(HomeErrors.NoHome);
        if (me.Relation != ResidentRelation.Owner) return Result.Failure<bool>(HomeErrors.OnlyOwner);
        var email = ResidentRules.NormalEmail(request.Email);
        return Result.Success((await residents.ListAsync(me.ComplexId, ct)).Any(r => r.Email == email && r.Account == ResidentAccount.Active));
    }
}

/// <summary>CU-1.06.09: «Extender contrato». La nueva fecha va después de la actual.</summary>
public sealed record ExtendTenantContractCommand(Guid UnitId, DateOnly? End) : IRequest<Result<HomeTenantDto>>;

public sealed class ExtendTenantContractValidator : AbstractValidator<ExtendTenantContractCommand>
{
    public ExtendTenantContractValidator() => RuleFor(x => x.End).NotNull().WithMessage("Elige la nueva fecha de fin");
}

public sealed class ExtendTenantContractHandler(IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ExtendTenantContractCommand, Result<HomeTenantDto>>
{
    public async Task<Result<HomeTenantDto>> Handle(ExtendTenantContractCommand request, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, request.UnitId, ct);
        if (me is null) return Result.Failure<HomeTenantDto>(HomeErrors.NoHome);
        if (me.Relation != ResidentRelation.Owner) return Result.Failure<HomeTenantDto>(HomeErrors.OnlyOwner);
        if (await MyHomeAccess.TenantAsync(residents, me, ct) is not { } found) return Result.Failure<HomeTenantDto>(HomeErrors.NoTenant);
        var t = (await residents.GetAsync(found.Id, ct))!;
        if (t.ContractEnd is { } current && request.End <= current)
            return Result.Failure<HomeTenantDto>(ResidentErrors.Field("end", $"Elige una fecha después del {TenantContract.Short(current)}"));
        var now = clock.GetUtcNow();
        t.ContractEnd = request.End;
        t.UpdatedAt = now;
        t.UpdatedBy = user.UserId;
        await residents.SaveChangesAsync(ct);
        return Result.Success(new HomeTenantDto(t.Id, t.FullName, t.Email ?? "", t.ContractStart, t.ContractEnd, t.Account == ResidentAccount.Active));
    }
}

/// <summary>«Reenviar invitación» al arrendatario que aún no activa (H01).</summary>
public sealed record ResendTenantInvitationCommand(Guid UnitId) : IRequest<Result<InvitationSentDto>>;

public sealed class ResendTenantInvitationHandler(IResidentRepository residents, IInvitationSender sender, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ResendTenantInvitationCommand, Result<InvitationSentDto>>
{
    public async Task<Result<InvitationSentDto>> Handle(ResendTenantInvitationCommand request, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, request.UnitId, ct);
        if (me is null) return Result.Failure<InvitationSentDto>(HomeErrors.NoHome);
        if (me.Relation != ResidentRelation.Owner) return Result.Failure<InvitationSentDto>(HomeErrors.OnlyOwner);
        if (await MyHomeAccess.TenantAsync(residents, me, ct) is not { } found) return Result.Failure<InvitationSentDto>(HomeErrors.NoTenant);
        var t = (await residents.GetAsync(found.Id, ct))!;
        if (t.Account == ResidentAccount.Active || t.Email is null) return Result.Failure<InvitationSentDto>(HomeErrors.NothingToResend);
        return Result.Success(await Invitations.ReissueAsync(t, t.Email, residents, sender, user.UserId, clock.GetUtcNow(), ct));
    }
}

public enum AccessClosedBy
{
    Owner,
    Admin,
    ContractEnd,
}

/// <summary>
/// Cierra el acceso de un arrendatario o del vendedor (CU-1.06.09 a .11): queda retirado, sin vínculo con la unidad, sus vehículos
/// de baja y su núcleo familiar, sus visitas y sus reservas futuras cancelados. La reserva que ya empezó se respeta.
/// </summary>
internal static class TenantAccess
{
    public static async Task CloseAsync(Resident t, AccessClosedBy by, Guid? actor, IResidentRepository residents, DateTimeOffset now, CancellationToken ct)
    {
        t.Account = ResidentAccount.Retired;
        t.AccountAt = now;
        t.InviteTokenHash = null;
        t.InviteExpiresAt = null;
        t.UpdatedAt = now;
        t.UpdatedBy = actor;
        if (t.UserId is { } uid)
        {
            await residents.UnlinkAsync(t.UnitId, uid, ct);
            foreach (var v in await residents.VehiclesOfAsync(t.UnitId, uid, ct))
            {
                if (v.Status == VehicleStatus.Deactivated) continue;
                v.Status = VehicleStatus.Deactivated;
                v.DeactivatedAt = now;
                v.DeactivatedBy = by == AccessClosedBy.Admin ? DeactivatedBy.Admin : DeactivatedBy.ContractEnd;
                v.UpdatedAt = now;
            }
            foreach (var m in await residents.MembersAddedByAsync(t.UnitId, uid, ct))
            {
                m.RemovedAt = now;
                m.UpdatedAt = now;
            }
            foreach (var visit in await residents.VisitsOfAsync(t.UnitId, uid, ct))
            {
                if (VisitRules.StatusAt(visit, now) is VisitStatus.Expired or VisitStatus.Cancelled) continue;
                visit.CancelledAt = now;
                visit.UpdatedAt = now;
            }
            foreach (var b in await residents.BookingsOfAsync(t.UnitId, uid, ct))
            {
                if (BookingRules.Start(b) <= now) continue;
                b.Status = BookingStatus.Cancelled;
                b.Reason = $"Se canceló: terminó el acceso de {b.BookedByName}";
                b.ClosedAt = now;
            }
        }
        await residents.SaveChangesAsync(ct);
    }
}

/// <summary>CU-1.06.10: el propietario retira a su arrendatario desde Mi hogar; se avisa a la administración.</summary>
public sealed record RetireTenantCommand(Guid UnitId) : IRequest<Result>;

public sealed class RetireTenantHandler(IResidentRepository residents, IResidentNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<RetireTenantCommand, Result>
{
    public async Task<Result> Handle(RetireTenantCommand request, CancellationToken ct)
    {
        var (me, _) = await MyHomeAccess.LoadAsync(residents, user, request.UnitId, ct);
        if (me is null) return Result.Failure(HomeErrors.NoHome);
        if (me.Relation != ResidentRelation.Owner) return Result.Failure(HomeErrors.OnlyOwner);
        if (await MyHomeAccess.TenantAsync(residents, me, ct) is not { } found) return Result.Failure(HomeErrors.NoTenant);
        var t = (await residents.GetAsync(found.Id, ct))!;
        await TenantAccess.CloseAsync(t, AccessClosedBy.Owner, user.UserId, residents, clock.GetUtcNow(), ct);
        await notifier.NotifyAsync(t.ComplexId, "administración", $"{me.FullName} retiró a su arrendatario {t.FullName}", ct);
        return Result.Success();
    }
}

/// <summary>CU-1.06.10: la administradora revoca el acceso de un arrendatario desde la ficha; se avisa al propietario.</summary>
public sealed record RevokeResidentCommand(Guid ComplexId, Guid ResidentId) : IRequest<Result>;

public sealed class RevokeResidentHandler(
    IResidentialRepository repo, IResidentRepository residents, IResidentNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<RevokeResidentCommand, Result>
{
    public async Task<Result> Handle(RevokeResidentCommand request, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var t = await residents.GetAsync(request.ResidentId, ct);
        if (t is null || t.ComplexId != request.ComplexId) return Result.Failure(ResidentErrors.NotFound);
        if (!TenantContract.Current(t)) return Result.Failure(ResidentErrors.CannotRevoke);
        await TenantAccess.CloseAsync(t, AccessClosedBy.Admin, user.UserId, residents, clock.GetUtcNow(), ct);
        await notifier.NotifyAsync(t.ComplexId, "propietario", $"La administración revocó el acceso de {t.FullName}", ct);
        return Result.Success();
    }
}

/// <summary>
/// CU-1.06.09, tarea diaria: 7 días antes del fin avisa al propietario y al arrendatario; después de 3 días de gracia cierra el acceso
/// y avisa a la administración.
/// </summary>
public sealed record ReviewTenantContractsCommand : IRequest<Result<int>>;

public sealed class ReviewTenantContractsHandler(IResidentRepository residents, IResidentNotifier notifier, TimeProvider clock)
    : IRequestHandler<ReviewTenantContractsCommand, Result<int>>
{
    public async Task<Result<int>> Handle(ReviewTenantContractsCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = ColombiaDate.Of(now);
        var closed = 0;
        foreach (var t in await residents.TenantsWithContractAsync(ct))
        {
            var end = t.ContractEnd!.Value;
            if (today > end.AddDays(TenantContract.GraceDays))
            {
                await TenantAccess.CloseAsync(t, AccessClosedBy.ContractEnd, null, residents, now, ct);
                await notifier.NotifyAsync(t.ComplexId, "administración", $"Se cerró el acceso de {t.FullName}: su contrato terminó el {TenantContract.Short(end)}", ct);
                closed++;
            }
            else if (today >= end.AddDays(-TenantContract.NoticeDays) && t.ContractNoticeFor != end)
            {
                t.ContractNoticeFor = end;
                await residents.SaveChangesAsync(ct);
                await notifier.NotifyAsync(t.ComplexId, "propietario y arrendatario", $"El contrato de {t.FullName} termina el {TenantContract.Short(end)}", ct);
            }
        }
        return Result.Success(closed);
    }
}

/// <summary>
/// CU-1.06.12: el propietario que no vive en la unidad solo ve cuotas y arrendatarios; no registra vehículos ni visitantes.
/// Sin registro de residente (cuentas anteriores a E06) se toma como quien vive ahí.
/// </summary>
internal static class ResidentRole
{
    public static async Task<bool> LivesThereAsync(IResidentRepository residents, Guid userId, Guid unitId, CancellationToken ct)
    {
        var mine = (await residents.OfUserAsync(userId, ct)).Where(r => r.UnitId == unitId && r.Account == ResidentAccount.Active).ToList();
        return mine.Count == 0 || mine.Any(r => r.Relation == ResidentRelation.Tenant || r.LivesInUnit);
    }
}
