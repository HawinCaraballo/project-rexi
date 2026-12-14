import { AHORA, comprobantesPorValidar, cuotas, residentePrincipal, unidades, type Pago } from "@/data";

/** Supuesto (H04): un comprobante con más de N días sin validar se resalta en rojo. N = 5. */
export const DIAS_ALERTA = 5;

/**
 * Supuesto: día en que el residente subió cada comprobante. Los datos de ejemplo solo traen la
 * fecha de pago, así que se inventa una por unidad para mostrar la antigüedad.
 */
const SUBIDO: Record<string, string> = {
  "B-102": "2026-12-03",
  "A-104": "2026-12-05",
  "A-201": "2026-12-09",
  "B-301": "2026-12-10",
  "B-402": "2026-12-10",
};

const DIA = 24 * 60 * 60 * 1000;

/** Días completos desde que se subió el comprobante hasta hoy. */
export function diasSinValidar(p: Pago): number {
  // Los comprobantes nuevos de la demo se subieron el mismo día del pago.
  const subido = (p.id.includes("-demo-") ? undefined : SUBIDO[p.unidadId]) ?? p.fecha;
  return Math.floor((new Date(AHORA).getTime() - new Date(`${subido}T00:00:00-05:00`).getTime()) / DIA);
}

export const atrasado = (p: Pago) => diasSinValidar(p) > DIAS_ALERTA;

/** Para «Por atender» del panel. */
export const comprobantesAtrasados = () => comprobantesPorValidar.filter(atrasado).length;

/**
 * Punto 8 · estado «Muchos»: 26 comprobantes inventados (uno por unidad, cuota de Diciembre),
 * solo para ver la paginación. No entran al almacén de la demo ni cambian la mora de nadie.
 */
export function muchosComprobantes(): Pago[] {
  return unidades.slice(0, 26).map((u, i) => {
    const cuota = cuotas.find((c) => c.unidadId === u.id && c.periodo === "2026-12");
    return {
      id: `pago-muchos-${i + 1}`,
      unidadId: u.id,
      cuotaIds: cuota ? [cuota.id] : [],
      monto: cuota?.total ?? 0,
      fecha: `2026-12-${String(1 + (i % 10)).padStart(2, "0")}`,
      medio: i % 3 === 0 ? "consignacion" : "transferencia",
      referencia: `REF-9${String(i + 1).padStart(5, "0")}`,
      origen: "comprobante_residente",
      estado: "en_validacion",
      reportadoPor: residentePrincipal(u.id).nombre,
    };
  });
}
