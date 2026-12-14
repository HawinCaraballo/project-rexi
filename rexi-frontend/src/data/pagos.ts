/**
 * Pagos de ejemplo (F2b). El pago se hace por fuera: la administradora lo
 * registra, o el residente sube el comprobante y ella lo valida.
 * Referencias inventadas.
 */
import { AHORA, conjunto, unidades } from "./conjunto";
import { cuotaId, cuotas, cuotasDeUnidad } from "./cuotas";
import {
  ABONO_PARCIAL,
  DICIEMBRE_RECHAZADO,
  MONTO_ABONO,
  MONTO_EXTRA,
  MORA_CON_COMPROBANTE,
  PAGO_ANULADO,
  SALDO_A_FAVOR,
  decEnValidacion,
  enMoraDos,
  enMoraUna,
  noPagoDiciembre,
} from "./escenarios";
import { residentePrincipal } from "./residentes";
import type { Cuota, EstadoCuenta, MedioPago, Pago, ResumenCuenta } from "./tipos";

const MEDIOS: MedioPago[] = ["transferencia", "consignacion", "transferencia", "efectivo"];

function totalDe(unidadId: string, periodo: string): number {
  return cuotas.find((c) => c.id === cuotaId(unidadId, periodo))!.total;
}

function crearPagos(): Pago[] {
  const pagos: Pago[] = [];
  let n = 0;
  const siguiente = () => ++n;

  unidades.forEach((u, i) => {
    const medio = MEDIOS[i % MEDIOS.length];
    const porComprobante = i % 3 === 0;
    const quien = residentePrincipal(u.id).id;

    const aplicado = (periodo: string, monto: number, fecha: string): Pago => {
      const k = siguiente();
      return {
        id: `pago-${k}`,
        unidadId: u.id,
        cuotaIds: [cuotaId(u.id, periodo)],
        monto,
        fecha,
        medio,
        referencia: `REF-${String(k).padStart(6, "0")}`,
        origen: porComprobante ? "comprobante_residente" : "registro_administradora",
        estado: "aplicado",
        reportadoPor: porComprobante ? quien : undefined,
      };
    };

    // Octubre
    if (!enMoraDos.has(u.id)) {
      pagos.push(aplicado("2026-10", totalDe(u.id, "2026-10"), `2026-10-${String(5 + (i % 9)).padStart(2, "0")}`));
    }

    // Noviembre
    if (!enMoraDos.has(u.id) && !enMoraUna.has(u.id)) {
      let monto = totalDe(u.id, "2026-11");
      if (u.id === ABONO_PARCIAL) monto = MONTO_ABONO;
      if (u.id === SALDO_A_FAVOR) monto += MONTO_EXTRA;
      pagos.push(aplicado("2026-11", monto, `2026-11-${String(4 + (i % 10)).padStart(2, "0")}`));
    }

    // Diciembre
    const totalDic = totalDe(u.id, "2026-12");
    if (!noPagoDiciembre(u.id)) {
      if (u.id === PAGO_ANULADO) {
        const duplicado = aplicado("2026-12", totalDic, "2026-12-03");
        pagos.push({ ...duplicado, estado: "anulado", motivo: "Registrado dos veces por error" });
      }
      pagos.push(aplicado("2026-12", totalDic, `2026-12-${String(2 + (i % 8)).padStart(2, "0")}`));
    }

    if (decEnValidacion.has(u.id)) {
      const k = siguiente();
      pagos.push({
        id: `pago-${k}`,
        unidadId: u.id,
        cuotaIds: [cuotaId(u.id, "2026-12")],
        monto: totalDic,
        fecha: "2026-12-10",
        medio: "transferencia",
        referencia: `REF-${String(k).padStart(6, "0")}`,
        origen: "comprobante_residente",
        estado: "en_validacion",
        reportadoPor: quien,
      });
    }

    if (u.id === DICIEMBRE_RECHAZADO) {
      const k = siguiente();
      pagos.push({
        id: `pago-${k}`,
        unidadId: u.id,
        cuotaIds: [cuotaId(u.id, "2026-12")],
        monto: totalDic - 100_000,
        fecha: "2026-12-08",
        medio: "consignacion",
        referencia: `REF-${String(k).padStart(6, "0")}`,
        origen: "comprobante_residente",
        estado: "rechazado",
        reportadoPor: quien,
        motivo: "El monto no coincide con lo recibido en la cuenta",
      });
    }

    if (u.id === MORA_CON_COMPROBANTE) {
      const k = siguiente();
      pagos.push({
        id: `pago-${k}`,
        unidadId: u.id,
        cuotaIds: [cuotaId(u.id, "2026-10"), cuotaId(u.id, "2026-11")],
        monto: totalDe(u.id, "2026-10") + totalDe(u.id, "2026-11"),
        fecha: "2026-12-10",
        medio: "transferencia",
        referencia: `REF-${String(k).padStart(6, "0")}`,
        origen: "comprobante_residente",
        estado: "en_validacion",
        reportadoPor: quien,
      });
    }
  });

  return pagos;
}

export const pagos: Pago[] = crearPagos();

/** `lista`: los pagos del almacén de la demo (`useDemo().pagos`); sin ella, los de ejemplo. */
export function pagosDeUnidad(unidadId: string, lista: Pago[] = pagos): Pago[] {
  return lista.filter((p) => p.unidadId === unidadId);
}

/** Comprobantes por validar (A5 y bandeja de pendientes de A1). */
export const comprobantesPorValidar: Pago[] = pagos.filter((p) => p.estado === "en_validacion");

/**
 * Lo que la cuota le carga a la cuenta. El saldo a favor aplicado ya salió de
 * un pago anterior, así que se suma de vuelta para no descontarlo dos veces.
 */
function cargo(c: Cuota): number {
  return c.total + c.saldoAFavorAplicado;
}

/** Lo que queda por pagar de cada cuota, aplicando los pagos de la más antigua a la más reciente. */
export function saldoPorCuota(unidadId: string, lista: Pago[] = pagos): { cuota: Cuota; pendiente: number }[] {
  let disponible = pagosDeUnidad(unidadId, lista)
    .filter((p) => p.estado === "aplicado")
    .reduce((s, p) => s + p.monto, 0);
  return cuotasDeUnidad(unidadId).map((cuota) => {
    const abono = Math.min(disponible, cargo(cuota));
    disponible -= abono;
    return { cuota, pendiente: cargo(cuota) - abono };
  });
}

/** Estado de cuenta resumido de una unidad a la fecha del prototipo. */
export function resumenCuenta(unidadId: string, ahora: string = AHORA, lista: Pago[] = pagos): ResumenCuenta {
  const hoy = ahora.slice(0, 10);
  const detalle = saldoPorCuota(unidadId, lista);
  const totalCuotas = detalle.reduce((s, d) => s + cargo(d.cuota), 0);
  const totalAplicado = pagosDeUnidad(unidadId, lista)
    .filter((p) => p.estado === "aplicado")
    .reduce((s, p) => s + p.monto, 0);
  const saldoPendiente = detalle.reduce((s, d) => s + d.pendiente, 0);
  const saldoAFavor = Math.max(0, totalAplicado - totalCuotas);
  const cuotasVencidas = detalle.filter((d) => d.pendiente > 0 && d.cuota.fechaLimite < hoy).length;
  const enValidacion = pagosDeUnidad(unidadId, lista).some((p) => p.estado === "en_validacion");

  const { reglas } = conjunto;
  const hayReglaDeBloqueo = reglas.bloquearReservasPorMora || reglas.bloquearVisitantesPorMora;
  const alcanzaUmbral = cuotasVencidas >= reglas.cuotasVencidasParaBloqueo;

  let estado: EstadoCuenta;
  if (enValidacion) estado = "pago_en_validacion";
  else if (cuotasVencidas > 0) estado = "en_mora";
  else if (saldoPendiente > 0) estado = "pendiente";
  else estado = "pagado";

  return {
    unidadId,
    estado,
    saldoPendiente,
    saldoAFavor,
    cuotasVencidas,
    bloqueosActivos: hayReglaDeBloqueo && alcanzaUmbral && !enValidacion,
    bloqueosSuspendidos: hayReglaDeBloqueo && alcanzaUmbral && enValidacion,
  };
}

/** Tabla de cartera: una fila por unidad. */
export function cartera(lista: Pago[] = pagos): ResumenCuenta[] {
  return unidades.map((u) => resumenCuenta(u.id, AHORA, lista));
}
