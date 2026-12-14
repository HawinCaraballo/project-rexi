/**
 * Estado de la cuenta de cada residente en los wireframes de F6.
 * Los datos base salen de @/data; aquí se agregan, como *Supuesto*, los casos que
 * F6 pide ver y que los datos de ejemplo no traen: enlace vencido, sin cuenta y retirado.
 */
import { residentes, type Residente } from "@/data";

export type Cuenta = "activo" | "invitado" | "vencido" | "sin-cuenta" | "retirado";

/** Supuesto: fechas de envío de las invitaciones pendientes y casos extra. */
const extra: Record<string, { cuenta: Cuenta; fecha: string }> = {
  "res-p-A-404": { cuenta: "invitado", fecha: "2026-12-09" },
  "res-p-B-503": { cuenta: "vencido", fecha: "2026-12-01" },
  "res-p-A-503": { cuenta: "sin-cuenta", fecha: "2026-11-20" },
  "res-a-A-504": { cuenta: "retirado", fecha: "2026-11-30" },
  "res-p-B-204": { cuenta: "sin-cuenta", fecha: "2026-12-04" },
};

/**
 * Supuesto: por qué alguien quedó sin cuenta. Sin correo (lo registró la administradora así) o porque
 * abrió la invitación y no aceptó la autorización de datos (F6, T6).
 */
export type MotivoSinCuenta = "sin-correo" | "sin-autorizacion";
const motivoSinCuenta: Record<string, MotivoSinCuenta> = { "res-p-B-204": "sin-autorizacion" };
export const motivoSinCuentaDe = (r: Residente): MotivoSinCuenta => motivoSinCuenta[r.id] ?? "sin-correo";

/** Supuesto: fin de contrato movido para ver los días de gracia en la ficha (B-103 terminó hace 2 días). */
const finSupuesto: Record<string, string> = { "res-a-B-103": "2026-12-09" };
export const finContratoDe = (r: Residente): string | undefined => finSupuesto[r.id] ?? r.finContrato;

/** Días de aviso antes del fin del contrato y días de gracia después (F6). */
export const AVISO_CONTRATO = 7;
export const GRACIA_CONTRATO = 3;

export function cuentaDe(r: Residente): Cuenta {
  return extra[r.id]?.cuenta ?? (r.estadoCuenta === "revocado" ? "retirado" : r.estadoCuenta);
}

/** Fecha del último cambio de la cuenta: envío de la invitación, alta sin cuenta o retiro. */
export function fechaCuenta(r: Residente): string | undefined {
  return extra[r.id]?.fecha;
}

export const textoCuenta: Record<Cuenta, string> = {
  activo: "Activo",
  invitado: "Invitado",
  vencido: "Enlace vencido",
  "sin-cuenta": "Sin cuenta",
  retirado: "Retirado",
};

/** Aviso de fin de contrato del arrendatario: 7 días antes y en los 3 de gracia (F6). */
export function textoFinContrato(opts: { paraPropietario: boolean; nombre: string; dias: number; fin: string; cierre: string }): string {
  const { paraPropietario, nombre, dias, fin, cierre } = opts;
  const verbo = dias < 0 ? "terminó" : "termina";
  return paraPropietario
    ? `El contrato de ${nombre} ${verbo} el ${fin}. Si no lo extiendes, su acceso se cierra el ${cierre}.`
    : `Tu contrato ${verbo} el ${fin}. Si tu propietario no lo extiende, tu acceso se cierra el ${cierre}.`;
}

export const textoRol = { propietario: "Propietario", arrendatario: "Arrendatario" } as const;

export function residentePorId(id: string): Residente | undefined {
  return residentes.find((r) => r.id === id);
}

/** Directorio ordenado por unidad; el propietario va antes que su arrendatario. */
export const directorio: Residente[] = residentes.toSorted((a, b) => a.unidadId.localeCompare(b.unidadId) || a.rol.localeCompare(b.rol) * -1);

/** Nombre corto para saludos y botones: primer nombre. */
export const primerNombre = (nombre: string) => nombre.split(" ")[0];

/** Correo a medias para pantallas sin sesión: v***@example.com. */
export function correoOculto(correo: string): string {
  const [u, d] = correo.split("@");
  return `${u.charAt(0)}***@${d}`;
}

/** Lo que se cierra cuando un residente pierde el acceso (F6). Es una oración: va después de un punto. */
export const loQueSeCierra = "Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras";
