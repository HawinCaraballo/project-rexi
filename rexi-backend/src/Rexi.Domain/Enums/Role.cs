namespace Rexi.Domain.Enums;

/// <summary>
/// Roles de la plataforma. Las tres superficies del producto: administradora (Admin),
/// residente (Owner y Tenant) y portería (Guard). SuperAdmin opera la plataforma.
/// </summary>
public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Owner = "Owner";
    public const string Tenant = "Tenant";
    public const string Guard = "Guard";

    public static readonly IReadOnlyList<string> All = [SuperAdmin, Admin, Owner, Tenant, Guard];
}
