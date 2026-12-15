// Sin "use client": el marco (componente de servidor) lee esta tabla para decidir si protege la superficie.
import { HOME_BY_ROLE, type Role } from "@/types/permissions";

/** Quién entra a cada superficie (docs/architecture/frontend.md §3.1). */
export const ROLES_POR_SUPERFICIE = {
  administradora: ["SuperAdmin", "Admin"],
  residente: ["Owner", "Tenant"],
  porteria: ["Guard"],
} as const satisfies Record<string, readonly Role[]>;

export type SuperficieProtegida = keyof typeof ROLES_POR_SUPERFICIE;

/**
 * Adónde va cada uno: sin sesión, a ingresar; con otro rol, a su inicio.
 * Pendiente: el ingreso de portería (/porteria/ingreso) aún es de la demo; mientras tanto portería ingresa por el mismo formulario.
 */
export function destinoGuardia(superficie: SuperficieProtegida, role: Role | null): string | null {
  if (!role) return "/residente/ingresar";
  return (ROLES_POR_SUPERFICIE[superficie] as readonly Role[]).includes(role) ? null : HOME_BY_ROLE[role];
}
