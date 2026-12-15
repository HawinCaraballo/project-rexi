using Rexi.Domain.Enums;

namespace Rexi.API.Infrastructure;

/// <summary>Políticas por rol. Coinciden con los permisos de rexi-frontend (src/types/permissions.ts).</summary>
public static class Policies
{
    public const string ManageComplex = "CanManageComplex";
    public const string ManageFinance = "CanManageFinance";
    public const string Gate = "CanOperateGate";
    public const string Resident = "IsResident";

    public static void Add(Microsoft.AspNetCore.Authorization.AuthorizationOptions o)
    {
        o.AddPolicy(ManageComplex, p => p.RequireRole(Roles.SuperAdmin, Roles.Admin));
        o.AddPolicy(ManageFinance, p => p.RequireRole(Roles.Admin));
        o.AddPolicy(Gate, p => p.RequireRole(Roles.Guard, Roles.Admin));
        o.AddPolicy(Resident, p => p.RequireRole(Roles.Owner, Roles.Tenant));
    }
}
