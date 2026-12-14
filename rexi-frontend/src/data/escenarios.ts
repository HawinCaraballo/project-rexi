/**
 * Qué le pasa a cada unidad en los datos de ejemplo. Un solo lugar para
 * leer y cambiar los casos que muestra el prototipo (F2).
 */

/** Deben Octubre y Noviembre: 2 cuotas vencidas, alcanza el umbral de bloqueo. */
export const MORA_DOS_CUOTAS = ["A-303", "B-102", "B-404"] as const;
/** Deben Noviembre: 1 cuota vencida, en mora pero sin bloqueos. */
export const MORA_UNA_CUOTA = ["A-502", "B-201"] as const;
/** Abonó parte de Noviembre (F2: abono parcial). */
export const ABONO_PARCIAL = "B-503";
export const MONTO_ABONO = 300_000;
/** Pagó de más en Noviembre (F2: saldo a favor que descuenta Diciembre). */
export const SALDO_A_FAVOR = "A-401";
export const MONTO_EXTRA = 40_000;
/** Subieron el comprobante de Diciembre y espera validación. */
export const DICIEMBRE_EN_VALIDACION = ["A-104", "A-201", "B-301", "B-402"] as const;
/** En mora con comprobante de lo vencido en validación: bloqueos suspendidos (H04). */
export const MORA_CON_COMPROBANTE = "B-102";
/** Comprobante de Diciembre rechazado: el monto no coincide. */
export const DICIEMBRE_RECHAZADO = "A-402";
/** Diciembre sin pagar; todavía no vence (fecha límite 15). A-103 es el residente de la demo: así puede subir su comprobante. */
export const DICIEMBRE_PENDIENTE = ["A-102", "A-103", "A-203", "A-404", "B-104", "B-302", "B-501"] as const;
/** Tiene un pago anulado por duplicado (F2: se anula, no se borra). */
export const PAGO_ANULADO = "A-101";

const lista = (valores: readonly string[]) => new Set<string>(valores);

export const enMoraDos = lista(MORA_DOS_CUOTAS);
export const enMoraUna = lista(MORA_UNA_CUOTA);
export const decEnValidacion = lista(DICIEMBRE_EN_VALIDACION);
export const decPendiente = lista(DICIEMBRE_PENDIENTE);

/** Unidades que no pagaron Diciembre (todavía no vence). */
export function noPagoDiciembre(unidadId: string): boolean {
  return (
    enMoraDos.has(unidadId) ||
    enMoraUna.has(unidadId) ||
    unidadId === ABONO_PARCIAL ||
    decEnValidacion.has(unidadId) ||
    decPendiente.has(unidadId) ||
    unidadId === DICIEMBRE_RECHAZADO
  );
}
