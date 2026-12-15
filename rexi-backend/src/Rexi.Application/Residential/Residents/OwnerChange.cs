using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential.Residents;

/// <summary>Lo que muestra «Cambiar propietario» de una unidad (A3, CU-1.06.11).</summary>
public sealed record OwnerChangeInfoDto(
    Guid UnitId, string Unit, Guid? SellerId, string? SellerName, string? TenantName, IReadOnlyList<string> SellerOtherUnits, decimal BalanceDue);

public enum OwnerChangeOutcome
{
    Invited,
    NoAccount,
    Added,
}

public sealed record OwnerChangedDto(OwnerChangeOutcome Outcome, Guid ResidentId, string Name);

public static class OwnerChangeErrors
{
    public static readonly Error UnitNotFound = new(ErrorKind.NotFound, "Esta unidad ya no existe");
}

internal static class OwnerChangeData
{
    public static async Task<(IReadOnlyList<Resident> Sellers, Resident? Tenant, Dictionary<Guid, string> Labels)> LoadAsync(
        IResidentRepository residents, Guid complexId, Guid unitId, CancellationToken ct)
    {
        var all = await residents.ListAsync(complexId, ct);
        var labels = ResidentText.Labels(await residents.UnitsAsync(complexId, ct));
        var sellers = all.Where(r => r.UnitId == unitId && r.Relation == ResidentRelation.Owner && r.Account != ResidentAccount.Retired)
            .OrderBy(r => r.CreatedAt).ToList();
        var tenant = all.Where(r => r.UnitId == unitId && TenantContract.Current(r)).OrderByDescending(r => r.CreatedAt).FirstOrDefault();
        return (sellers, tenant, labels);
    }
}

/// <summary>CU-1.06.11: el propietario actual, su arrendatario, las unidades que conserva y el saldo de la unidad.</summary>
public sealed record GetOwnerChangeQuery(Guid ComplexId, Guid UnitId) : IRequest<Result<OwnerChangeInfoDto>>;

public sealed class GetOwnerChangeHandler(IResidentialRepository repo, IResidentRepository residents, IFinanceRepository finance, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetOwnerChangeQuery, Result<OwnerChangeInfoDto>>
{
    public async Task<Result<OwnerChangeInfoDto>> Handle(GetOwnerChangeQuery request, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<OwnerChangeInfoDto>(access.Error!);
        var (sellers, tenant, labels) = await OwnerChangeData.LoadAsync(residents, request.ComplexId, request.UnitId, ct);
        if (!labels.ContainsKey(request.UnitId)) return Result.Failure<OwnerChangeInfoDto>(OwnerChangeErrors.UnitNotFound);
        var seller = sellers.FirstOrDefault();
        var others = seller is null ? [] : (await residents.ListAsync(request.ComplexId, ct))
            .Where(r => r.UnitId != request.UnitId && r.Relation == ResidentRelation.Owner && r.Account != ResidentAccount.Retired
                && ResidentRules.PersonKey(r.Document) == ResidentRules.PersonKey(seller.Document))
            .Select(r => labels.GetValueOrDefault(r.UnitId, "")).Distinct().Order(StringComparer.Ordinal).ToList();
        var account = AccountBuilder.Build(request.UnitId, "", "", ResidentRelation.Owner,
            await finance.GetSentFeesForUnitAsync(request.UnitId, ct), await finance.GetAllPaymentsForUnitAsync(request.UnitId, ct), ColombiaDate.Of(clock.GetUtcNow()));
        return Result.Success(new OwnerChangeInfoDto(
            request.UnitId, labels[request.UnitId], seller?.Id, seller?.FullName, tenant?.FullName, others, account.BalanceDue));
    }
}

/// <summary>
/// CU-1.06.11: registra la venta. El vendedor y su arrendatario pierden el acceso a la unidad (con todo lo suyo); la deuda y el
/// historial de pagos quedan en la unidad (*Supuesto*: confirmar con el abogado, Ley 675 art. 29). El comprador recibe su invitación,
/// queda sin cuenta si no tiene correo, o se le agrega la unidad si ya tiene cuenta. Idempotente por <see cref="RequestId"/>.
/// </summary>
public sealed record ChangeOwnerCommand(
    Guid ComplexId, Guid UnitId, Guid? RequestId, DateOnly? SaleDate, string? Name, string? Document, string? Phone, string? Email, bool NoEmail)
    : IRequest<Result<OwnerChangedDto>>;

public sealed class ChangeOwnerValidator : AbstractValidator<ChangeOwnerCommand>
{
    public ChangeOwnerValidator()
    {
        RuleFor(x => x.SaleDate).NotNull().WithMessage("Elige la fecha de la venta");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Escribe el nombre completo").MaximumLength(120);
        RuleFor(x => x.Document).NotEmpty().WithMessage("Escribe el documento").MaximumLength(30);
        RuleFor(x => x.Phone).NotEmpty().WithMessage("Escribe el celular").MaximumLength(30);
        When(x => !x.NoEmail, () => RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Escribe el correo o marca que no tiene")
            .Must(e => ResidentEmail.Pattern().IsMatch(e!.Trim())).WithMessage(ResidentEmail.Invalid)
            .MaximumLength(254));
    }
}

public sealed class ChangeOwnerHandler(
    IResidentialRepository repo, IResidentRepository residents, IInvitationSender sender, IResidentNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ChangeOwnerCommand, Result<OwnerChangedDto>>
{
    public async Task<Result<OwnerChangedDto>> Handle(ChangeOwnerCommand request, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<OwnerChangedDto>(access.Error!);

        // Reintento con la misma llave: devuelve lo que ya se hizo, sin repetir el cierre ni la invitación.
        if (request.RequestId is { } key && (await residents.ByRequestAsync(request.ComplexId, key, ct)) is { Count: > 0 } done)
        {
            var b = done[0];
            var outcome = b.Account == ResidentAccount.NoAccount ? OwnerChangeOutcome.NoAccount
                : b.Account == ResidentAccount.Active ? OwnerChangeOutcome.Added : OwnerChangeOutcome.Invited;
            return Result.Success(new OwnerChangedDto(outcome, b.Id, b.FullName));
        }

        var (sellers, tenant, labels) = await OwnerChangeData.LoadAsync(residents, request.ComplexId, request.UnitId, ct);
        if (!labels.ContainsKey(request.UnitId)) return Result.Failure<OwnerChangedDto>(OwnerChangeErrors.UnitNotFound);
        var now = clock.GetUtcNow();
        if (request.SaleDate > ColombiaDate.Of(now)) return Result.Failure<OwnerChangedDto>(ResidentErrors.Field("saleDate", "La venta no puede ser en el futuro"));
        var document = ResidentRules.PersonKey(request.Document!);
        if (sellers.Any(s => ResidentRules.PersonKey(s.Document) == document))
            return Result.Failure<OwnerChangedDto>(ResidentErrors.Field("document", "Es el documento del propietario actual"));
        var email = request.NoEmail ? null : ResidentRules.NormalEmail(request.Email!);
        if (email is not null && sellers.Any(s => s.Email == email))
            return Result.Failure<OwnerChangedDto>(ResidentErrors.Field("email", "Es el correo del propietario actual"));

        // El vendedor y su arrendatario pierden el acceso a esta unidad; conserva las demás.
        foreach (var s in sellers) await TenantAccess.CloseAsync((await residents.GetAsync(s.Id, ct))!, AccessClosedBy.Admin, user.UserId, residents, now, ct);
        if (tenant is not null) await TenantAccess.CloseAsync((await residents.GetAsync(tenant.Id, ct))!, AccessClosedBy.Admin, user.UserId, residents, now, ct);

        var all = await residents.ListAsync(request.ComplexId, ct);
        var existing = email is null ? null
            : all.OrderBy(r => r.CreatedAt).FirstOrDefault(r => r.Email == email && r.Account == ResidentAccount.Active && r.UserId is not null);
        // *Supuesto:* el formulario no pregunta si vive ahí; el comprador queda como quien vive en la unidad.
        var buyer = new Resident
        {
            ComplexId = request.ComplexId, UnitId = request.UnitId, Relation = ResidentRelation.Owner,
            FullName = existing?.FullName ?? request.Name!.Trim(), Document = existing?.Document ?? request.Document!.Trim(),
            Phone = existing?.Phone ?? request.Phone!.Trim(), Email = email, LivesInUnit = true, AccountAt = now, RequestId = request.RequestId,
            CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId, UpdatedBy = user.UserId,
        };
        string? token = null;
        OwnerChangeOutcome result;
        if (existing is not null)
        {
            buyer.UserId = existing.UserId;
            buyer.Account = ResidentAccount.Active;
            buyer.DataConsentAt = existing.DataConsentAt;
            await residents.LinkAsync(request.ComplexId, request.UnitId, existing.UserId!.Value, ResidentRelation.Owner, ct);
            result = OwnerChangeOutcome.Added;
        }
        else if (email is null)
        {
            buyer.Account = ResidentAccount.NoAccount;
            buyer.NoAccountReason = NoAccountReason.NoEmail;
            result = OwnerChangeOutcome.NoAccount;
        }
        else
        {
            (token, buyer.InviteTokenHash) = ResidentRules.NewToken();
            buyer.Account = ResidentAccount.Invited;
            buyer.InviteExpiresAt = now.AddDays(ResidentRules.InviteDays);
            result = OwnerChangeOutcome.Invited;
        }
        residents.Add(buyer);
        await residents.SaveChangesAsync(ct);
        if (token is not null) await sender.SendAsync(email!, buyer.FullName, token, buyer.InviteExpiresAt!.Value, ct);
        foreach (var s in sellers)
            await notifier.NotifyAsync(request.ComplexId, "propietario", $"{s.FullName} ya no es propietario de {labels[request.UnitId]} desde el {TenantContract.Short(request.SaleDate!.Value)}", ct);
        return Result.Success(new OwnerChangedDto(result, buyer.Id, buyer.FullName));
    }
}
