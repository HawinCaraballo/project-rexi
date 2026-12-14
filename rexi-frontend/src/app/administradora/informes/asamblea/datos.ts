/**
 * F8c · Informe de asamblea (A7). Solo cifras agregadas: ni nombres ni montos por unidad (Ley 1581).
 * Recaudo, cartera, PQRS y reservas salen de los datos de ejemplo. Los accesos son un promedio inventado.
 */
import { AHORA, cartera, cuotas, pagos, unidades } from "@/data";
import { pendiente, plazo, pqrsIniciales, habilesEntre, textoCategoria, type Categoria } from "../../../residente/pqrs/datos";
import { reservasIniciales, zonas } from "../../../residente/reservas/datos";

export const ANIO = "2026";
export const meses = Array.from({ length: 12 }, (_, i) => `${ANIO}-${String(i + 1).padStart(2, "0")}`);

/** Primer mes con datos en el prototipo: el conjunto empezó a usar la plataforma en Octubre. */
export const DATOS_DESDE = "2026-10";
export const HASTA_HOY = AHORA.slice(0, 7);

export function recaudo(desde: string, hasta: string) {
  const enRango = (mes: string) => mes >= desde && mes <= hasta;
  const facturado = cuotas.filter((c) => c.estado === "enviada" && enRango(c.periodo)).reduce((s, c) => s + c.total, 0);
  const recaudado = pagos.filter((p) => p.estado === "aplicado" && enRango(p.fecha.slice(0, 7))).reduce((s, p) => s + p.monto, 0);
  return { facturado, recaudado };
}

/** Cartera al corte de hoy (no depende del periodo). Solo conteos, sin unidades. */
export function antiguedad() {
  const c = cartera();
  const total = unidades.length;
  const una = c.filter((r) => r.cuotasVencidas === 1).length;
  const dosOMas = c.filter((r) => r.cuotasVencidas >= 2).length;
  const saldoMora = c.filter((r) => r.cuotasVencidas > 0).reduce((s, r) => s + r.saldoPendiente, 0);
  return { total, una, dosOMas, saldoMora };
}

export function resumenPqrs(desde: string, hasta: string) {
  const lista = pqrsIniciales.filter((p) => p.creada.slice(0, 7) >= desde && p.creada.slice(0, 7) <= hasta);
  const porCategoria = (Object.keys(textoCategoria) as Categoria[]).map((c) => ({ categoria: textoCategoria[c], n: lista.filter((p) => p.categoria === c).length })).filter((x) => x.n > 0);
  // Hasta la última respuesta: si se reabrió, cuenta la que la resolvió.
  const tiempos = lista.flatMap((p) => {
    const r = p.historial.findLast((e) => e.tipo === "respuesta");
    return r && !pendiente(p) ? [habilesEntre(p.creada, r.fecha)] : [];
  });
  const promedio = tiempos.length ? Math.round(tiempos.reduce((s, n) => s + n, 0) / tiempos.length) : null;
  const sinRespuesta = lista.filter(pendiente).length;
  const vencidas = lista.filter((p) => pendiente(p) && plazo(p).estado === "vencida").length;
  return { total: lista.length, porCategoria, promedio, sinRespuesta, vencidas };
}

export function usoZonas(desde: string, hasta: string) {
  return zonas.map((z) => ({ zona: z.nombre, n: reservasIniciales.filter((r) => r.zonaId === z.id && r.estado === "confirmada" && r.dia.slice(0, 7) >= desde && r.dia.slice(0, 7) <= hasta).length }));
}

/** Supuesto: promedio mensual inventado. En el producto sale de la bitácora de portería. */
const ACCESOS_MES = { visitantes: 204, vehiculos: 713, encomiendas: 62 };

export function accesos(desde: string, hasta: string) {
  const n = meses.filter((m) => m >= desde && m <= hasta && m >= DATOS_DESDE && m <= HASTA_HOY).length;
  return { meses: n, visitantes: ACCESOS_MES.visitantes * n, vehiculos: ACCESOS_MES.vehiculos * n, encomiendas: ACCESOS_MES.encomiendas * n };
}
