// Sin "use client": el marco (componente de servidor) lee esta tabla para decidir si protege la superficie.
import { HOME_BY_ROLE, type Role } from "@/types/permissions";

/** Quién entra a cada superficie (docs/architecture/frontend.md §3.1). */
export const ROLES_POR_SUPERFICIE = {
  administradora: ["SuperAdmin", "Admin"],
  residente: ["Owner", "Tenant"],
  porteria: ["Guard"],
} as const satisfies Record<string, readonly Role[]>;

export type SuperficieProtegida = keyof typeof ROLES_POR_SUPERFICIE;

/** Dónde se ingresa: la caseta tiene su propia pantalla. */
export const rutaIngreso = (porteria: boolean) => (porteria ? "/porteria/ingreso" : "/residente/ingresar");

/**
 * Adónde va cada uno: sin sesión, a ingresar; con otro rol, a su inicio.
 * Portería ingresa en la caseta con usuario y PIN, y desde ahí puede pasar al ingreso con correo.
 */
export function destinoGuardia(superficie: SuperficieProtegida, role: Role | null): string | null {
  if (!role) return rutaIngreso(superficie === "porteria");
  return (ROLES_POR_SUPERFICIE[superficie] as readonly Role[]).includes(role) ? null : HOME_BY_ROLE[role];
}
