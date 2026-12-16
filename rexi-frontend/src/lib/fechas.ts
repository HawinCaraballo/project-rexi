/** Fechas y horas del prototipo, siempre en la zona de Bogotá. */
import { AHORA } from "@/data";
import { USE_DEMO_DATA } from "@/lib/constants";

const zona = "America/Bogota";

/** Hoy en Bogotá, «2026-12-16». Con los datos de la demo, el día fijo de los datos de ejemplo (`AHORA`). */
export function hoy(): string {
  return USE_DEMO_DATA ? AHORA.slice(0, 10) : new Date().toLocaleDateString("en-CA", { timeZone: zona });
}

const dia = new Intl.DateTimeFormat("es-CO", { day: "numeric", month: "short", timeZone: zona });
const diaAnio = new Intl.DateTimeFormat("es-CO", { day: "numeric", month: "short", year: "numeric", timeZone: zona });
const hora = new Intl.DateTimeFormat("es-CO", { hour: "2-digit", minute: "2-digit", hour12: false, timeZone: zona });
const mes = new Intl.DateTimeFormat("es-CO", { month: "long", year: "numeric", timeZone: zona });

/**
 * Regla de Rexi (CEO, 2026-12-14): días y meses con mayúscula inicial, completos o abreviados.
 * «15 Dic», «Lunes 4 de Enero», «Lun a Vie». Intl los da en minúscula, así que todo texto de fecha pasa por aquí.
 */
export const conMayuscula = (s: string) =>
  s.replace(/\p{L}+/gu, (w) => (/^(ene|feb|mar|abr|may|jun|jul|ago|sep|sept|oct|nov|dic|enero|febrero|marzo|abril|mayo|junio|julio|agosto|septiembre|octubre|noviembre|diciembre|lun|mié|jue|vie|sáb|dom|lunes|martes|miércoles|jueves|viernes|sábado|domingo)$/.test(w) ? w[0].toUpperCase() + w.slice(1) : w));

const limpio = (s: string) => conMayuscula(s.replace(/\./g, ""));

/** "2026-12-15" o ISO completo → "15 Dic". */
export function fechaCorta(iso: string): string {
  return limpio(dia.format(new Date(iso.length === 10 ? `${iso}T12:00:00-05:00` : iso)));
}

export function fechaConAnio(iso: string): string {
  return limpio(diaAnio.format(new Date(iso.length === 10 ? `${iso}T12:00:00-05:00` : iso)));
}

/** ISO → "14:05". */
export function horaCorta(iso: string): string {
  return hora.format(new Date(iso));
}

/** "2026-12" → "Diciembre de 2026". */
export function nombrePeriodo(periodo: string): string {
  return conMayuscula(mes.format(new Date(`${periodo}-15T12:00:00-05:00`)));
}

/** Minutos entre dos fechas ISO → "2 h 15 min". */
export function duracion(desde: string, hasta: string): string {
  const min = Math.round(Math.abs(new Date(hasta).getTime() - new Date(desde).getTime()) / 60_000);
  const h = Math.floor(min / 60);
  const m = min % 60;
  return h ? (m ? `${h} h ${m} min` : `${h} h`) : `${m} min`;
}
