using System.Security.Cryptography;
using System.Text;
using Rexi.Application.Common;
using Rexi.Domain.Residential;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Residential.Residents;

public sealed record ResidentUnitRow(Guid Id, string Label);

public interface IResidentRepository
{
    Task<IReadOnlyList<Resident>> ListAsync(Guid complexId, CancellationToken ct);
    Task<Resident?> GetAsync(Guid id, CancellationToken ct);
    /// <summary>Filas con ese enlace de invitación, de cualquier conjunto.</summary>
    Task<IReadOnlyList<Resident>> ByTokenHashAsync(string hash, CancellationToken ct);
    Task<IReadOnlyList<Resident>> ByRequestAsync(Guid complexId, Guid requestId, CancellationToken ct);
    /// <summary>Unidades activas del conjunto con su etiqueta corta («A-101»).</summary>
    Task<IReadOnlyList<ResidentUnitRow>> UnitsAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Vehicle>> VehiclesAsync(Guid unitId, CancellationToken ct);
    Task<IReadOnlyList<Visit>> VisitsAsync(Guid unitId, CancellationToken ct);
    /// <summary>Vínculo de acceso de una cuenta activa con una unidad nueva (Mi cuenta, portería).</summary>
    Task LinkAsync(Guid complexId, Guid unitId, Guid userId, ResidentRelation relation, CancellationToken ct);
    void Add(Resident resident);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Correo de invitación. *Dato pendiente:* proveedor de correo; en desarrollo queda en el log.</summary>
public interface IInvitationSender
{
    Task SendAsync(string email, string name, string token, DateTimeOffset expiresAt, CancellationToken ct);
}

/// <summary>Estado de la cuenta como lo ve la administradora (A3): el guardado más «enlace vencido».</summary>
public enum AccountView
{
    Active,
    Invited,
    Expired,
    NoAccount,
    Retired,
}

/// <summary>Filtro «Cuenta» del directorio (CU-1.06.01).</summary>
public enum AccountFilter
{
    All,
    NotActivated,
    NoAccount,
    Retired,
}

public enum ResidentSort
{
    Name,
    Unit,
}

public static class ResidentRules
{
    /// <summary>El enlace de invitación dura 7 días (F6).</summary>
    public const int InviteDays = 7;

    public static AccountView View(Resident r, DateTimeOffset now) => r.Account switch
    {
        ResidentAccount.Active => AccountView.Active,
        ResidentAccount.Invited => r.InviteExpiresAt is { } end && end < now ? AccountView.Expired : AccountView.Invited,
        ResidentAccount.NoAccount => AccountView.NoAccount,
        _ => AccountView.Retired,
    };

    public static bool Matches(AccountFilter f, AccountView v) => f switch
    {
        AccountFilter.NotActivated => v is AccountView.Invited or AccountView.Expired,
        AccountFilter.NoAccount => v == AccountView.NoAccount,
        AccountFilter.Retired => v == AccountView.Retired,
        _ => true,
    };

    /// <summary>Misma persona: mismo documento en el conjunto, sin espacios ni mayúsculas.</summary>
    public static string PersonKey(string document) => new string(document.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();

    public static string NormalEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>Enlace nuevo: 32 bytes aleatorios en base64url; se guarda solo su SHA-256.</summary>
    public static (string Token, string Hash) NewToken()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return (token, Hash(token));
    }

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public sealed record ResidentRowDto(Guid Id, string Name, AccountView Account, Guid UnitId, string Unit, ResidentRelation Relation, string Document);

/// <summary>Unidad para «Nuevo propietario», con el propietario de hoy («Hoy: …») si lo tiene.</summary>
public sealed record ResidentUnitOptionDto(Guid Id, string Label, string? Owner);

/// <summary>Correo que ya tiene cuenta en el conjunto (CU-1.06.02-05).</summary>
public sealed record ResidentMatchDto(Guid Id, string Name, string Unit);

public enum CreateOwnerOutcome
{
    Invited,
    NoAccount,
    Added,
}

public sealed record CreateOwnerResultDto(CreateOwnerOutcome Outcome, Guid ResidentId, IReadOnlyList<string> Units, string? Email);

public sealed record ResidentPersonDto(Guid Id, string Name, ResidentRelation Relation);
public sealed record ResidentVehicleDto(Guid Id, string Plate, VehicleStatus Status);
public sealed record ResidentVisitorDto(Guid Id, string Name, VisitKind Kind, DateTimeOffset StartsAt);

public sealed record ResidentDetailDto(
    Guid Id, string Name, ResidentRelation Relation, Guid UnitId, string Unit, string Document, string Phone, string? Email,
    bool LivesInUnit, AccountView Account, DateTimeOffset AccountAt, DateTimeOffset? InviteExpiresAt, NoAccountReason? NoAccountReason,
    DateOnly? ContractEnd, string? RegisteredBy, IReadOnlyList<ResidentPersonDto> Housemates, IReadOnlyList<string> OtherUnits,
    IReadOnlyList<ResidentVehicleDto> Vehicles, IReadOnlyList<ResidentVisitorDto> Visitors, decimal BalanceDue, int OverdueCount);

public sealed record InvitationSentDto(string Email, DateTimeOffset ExpiresAt);

public static class ResidentErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Este residente ya no existe.");
    public static readonly Error UnitNotFound = new(ErrorKind.Validation, "Elige al menos una unidad");
    public static readonly Error CannotInvite = new(ErrorKind.Conflict, "Su cuenta ya está activa o retirada. No hay invitación que enviar.");
    public static Error EmailTaken(string name, string unit) => new(ErrorKind.Conflict, $"Ya lo usa {name} ({unit})");
}
