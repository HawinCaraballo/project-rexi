/**
 * Roles y permisos (docs/architecture/frontend.md §3.1).
 * Las tres superficies del producto: administradora (Admin), residente (Owner y Tenant) y portería (Guard).
 */
export type Role = "SuperAdmin" | "Admin" | "Owner" | "Tenant" | "Guard";

export const PERMISSIONS = {
  "complexes:manage": ["SuperAdmin", "Admin"],
  "structure:import": ["SuperAdmin", "Admin"],
  "owners:manage": ["SuperAdmin", "Admin"],
  "tenants:manage": ["SuperAdmin", "Admin", "Owner"],
  "fees:generate": ["Admin"],
  "fees:view": ["SuperAdmin", "Admin", "Owner", "Tenant"],
  "payments:register": ["Admin"],
  "payments:review": ["Admin"],
  "vehicles:approve": ["Admin"],
  "vehicles:register": ["Owner", "Tenant"],
  "vehicles:search": ["SuperAdmin", "Admin", "Guard"],
  "visitors:register": ["Owner", "Tenant"],
  "visitors:check-in": ["Guard"],
  "packages:receive": ["Guard"],
  "bookings:create": ["Owner", "Tenant"],
  "bookings:approve": ["Admin"],
  "announcements:publish": ["Admin"],
  "requests:manage": ["Admin"],
  "reports:view": ["SuperAdmin", "Admin"],
  "rules:manage": ["Admin"],
  "guards:manage": ["Admin"],
} as const satisfies Record<string, readonly Role[]>;

export type Permission = keyof typeof PERMISSIONS;

export function can(role: Role | null | undefined, permission: Permission): boolean {
  return !!role && (PERMISSIONS[permission] as readonly Role[]).includes(role);
}

/** Superficie de inicio de cada rol. */
export const HOME_BY_ROLE: Record<Role, string> = {
  SuperAdmin: "/administradora",
  Admin: "/administradora",
  Owner: "/residente/inicio",
  Tenant: "/residente/inicio",
  Guard: "/porteria",
};
