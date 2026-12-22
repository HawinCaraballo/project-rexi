import { fechaCorta } from "@/lib/fechas";
import type { AccountArrears, ResidentArrearsRule } from "./types";

/**
 * Textos de la mora del residente en Mi cuenta e Inicio (CU-1.02.06-03 y -04, CU-1.09.06). Los del prototipo cubren
 * las reservas; los visitantes y el aviso previo con la fecha que da la API se escriben con la guía de UX writing.
 */

/** Lo que bloquea cada regla, como acción («no puedes …», unidas con «y» como en el prototipo). */
const accion: Record<ResidentArrearsRule, string> = { "bloquear-reservas": "reservar zonas comunes", "bloquear-visitantes": "registrar visitantes" };
/** Lo que bloquea cada regla, como cosa («se bloquean …»). */
const cosa: Record<ResidentArrearsRule, string> = { "bloquear-reservas": "las reservas de zonas comunes", "bloquear-visitantes": "el registro de visitantes" };

const ACCESO = "Tu acceso y el de tu familia no cambian.";

export const cuotasVencidas = (n: number) => (n === 1 ? "1 cuota vencida" : `${n} cuotas vencidas`);

export const acciones = (reglas: ResidentArrearsRule[]) => reglas.map((r) => accion[r]).join(" y ");

/** Acceso rápido de Inicio que bloquea cada regla. */
export const accesoDeRegla: Record<ResidentArrearsRule, string> = {
  "bloquear-reservas": "/residente/reservas/nueva",
  "bloquear-visitantes": "/residente/visitantes/nuevo",
};

/** «Mientras te pones al día…»: solo si algo bloquea hoy. */
export function textoBloqueo(a: AccountArrears): string {
  return `Mientras te pones al día, no puedes ${acciones(a.blocked)}. ${ACCESO}`;
}

/** Aviso previo: la unidad ya llegó al umbral y el bloqueo aplica desde `appliesFrom`. */
export function textoAvisoPrevio(a: AccountArrears, dias: number): string {
  const cuando = dias <= 1 ? `Mañana, el ${fechaCorta(a.appliesFrom!)}` : `En ${dias} días, el ${fechaCorta(a.appliesFrom!)}`;
  return `${cuando}, ya no podrás ${acciones(a.upcoming)}. Ponte al día antes para evitarlo.`;
}

/** Segunda línea del aviso «Tienes N cuotas vencidas» de Mi cuenta. `conInteres`: el conjunto lo cobra y ya corre. */
export function textoMora(a: AccountArrears | null | undefined, conInteres: boolean): string {
  const interes = conInteres ? "Generan interés de mora simple. " : "";
  if (!a || a.rules.length === 0) return `${interes}${ACCESO}`;
  const desde = a.upcoming.length > 0 && a.appliesFrom ? fechaCorta(a.appliesFrom) : null;
  if (a.blocked.length > 0) {
    const luego = desde ? ` Desde el ${desde} tampoco podrás ${acciones(a.upcoming)}.` : "";
    return `Mientras te pones al día, no puedes ${acciones(a.blocked)}.${luego} ${ACCESO}`;
  }
  if (desde) return `${interes}Desde el ${desde} no podrás ${acciones(a.upcoming)}. Ponte al día antes para evitarlo. ${ACCESO}`;
  const verbo = a.rules.length === 1 && a.rules[0] === "bloquear-visitantes" ? "se bloquea" : "se bloquean";
  return `${interes}Si llegas a ${cuotasVencidas(a.overdueToBlock)}, ${verbo} ${a.rules.map((r) => cosa[r]).join(" y ")}; te avisamos ${a.noticeDays} días antes.`;
}

/** Lo que bloquea cada regla en el estado de cuenta de la administradora (el prototipo trae «Reservas de zonas comunes»). */
const bloqueoAdmin: Record<ResidentArrearsRule, string> = { "bloquear-reservas": "reservas de zonas comunes", "bloquear-visitantes": "registro de visitantes" };

/** Aviso del estado de cuenta de la administradora (CU-1.02.09, CU-1.09.06): los bloqueos que aplican hoy a la unidad. */
export function textoBloqueosAdmin(reglas: ResidentArrearsRule[]): string {
  const lista = reglas.map((r) => bloqueoAdmin[r]).join(" y ");
  return `Bloqueos por mora activos: ${lista.charAt(0).toUpperCase()}${lista.slice(1)}. Se quitan cuando la unidad quede al día.`;
}
