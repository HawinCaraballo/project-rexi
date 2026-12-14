/**
 * Cuotas de Octubre, Noviembre y Diciembre de 2026 para las 40 unidades.
 * Diciembre es "el mes" del prototipo; Octubre y Noviembre dan el historial
 * del estado de cuenta y los casos de mora.
 *
 * Cálculo (F2): (coef. unidad + parqueadero + depósito) × presupuesto anual ÷ 12.
 * Interés de mora: simple, sobre la cuota vencida, por días (nunca compuesto).
 */
import { conjunto, unidades } from "./conjunto";
import {
  ABONO_PARCIAL,
  MONTO_ABONO,
  MONTO_EXTRA,
  SALDO_A_FAVOR,
  enMoraDos,
  enMoraUna,
} from "./escenarios";
import type { Cuota, Periodo, Unidad } from "./tipos";

export const PERIODO_ACTUAL: Periodo = "2026-12";

/** Cuota extraordinaria de Diciembre aprobada por la asamblea (inventada). */
export const EXTRAORDINARIA_DICIEMBRE = {
  concepto: "Impermeabilización de cubiertas",
  totalConjunto: 3_200_000,
} as const;

interface DefPeriodo {
  periodo: Periodo;
  fechaLimite: string;
  generadaEl: string;
  enviadaEl: string;
}

const PERIODOS: DefPeriodo[] = [
  { periodo: "2026-10", fechaLimite: "2026-10-15", generadaEl: "2026-10-01T08:00:00-05:00", enviadaEl: "2026-10-01T09:30:00-05:00" },
  { periodo: "2026-11", fechaLimite: "2026-11-15", generadaEl: "2026-11-01T08:00:00-05:00", enviadaEl: "2026-11-01T09:30:00-05:00" },
  { periodo: "2026-12", fechaLimite: "2026-12-15", generadaEl: "2026-12-01T08:00:00-05:00", enviadaEl: "2026-12-02T09:00:00-05:00" },
];

function coeficienteTotal(u: Unidad): number {
  return u.coeficiente + u.coeficienteParqueadero + u.coeficienteDeposito;
}

function valorPorCoeficiente(coef: number): number {
  return Math.round((coef / 100) * (conjunto.presupuestoAnual / 12));
}

function diasEntre(desde: string, hasta: string): number {
  const ms = new Date(hasta).getTime() - new Date(`${desde}T00:00:00-05:00`).getTime();
  return Math.max(0, Math.floor(ms / 86_400_000));
}

/** Interés simple: capital × tasa mensual × días ÷ 30. */
export function interesSimple(capital: number, fechaLimite: string, alCorte: string): number {
  const tasa = conjunto.reglas.tasaInteresMoraMensual / 100;
  return Math.round(capital * tasa * (diasEntre(fechaLimite, alCorte) / 30));
}

function idCuota(unidadId: string, periodo: Periodo): string {
  return `cuota-${periodo}-${unidadId}`;
}

function crearCuotas(): Cuota[] {
  const cuotas: Cuota[] = [];
  const [oct, nov, dic] = PERIODOS;

  for (const u of unidades) {
    const base = valorPorCoeficiente(u.coeficiente);
    const parqueadero = valorPorCoeficiente(u.coeficienteParqueadero);
    const deposito = valorPorCoeficiente(u.coeficienteDeposito);
    const ordinaria = base + parqueadero + deposito;

    for (const p of [oct, nov]) {
      cuotas.push({
        id: idCuota(u.id, p.periodo),
        unidadId: u.id,
        periodo: p.periodo,
        fechaLimite: p.fechaLimite,
        valorBase: base,
        valorParqueadero: parqueadero,
        valorDeposito: deposito,
        valorExtraordinaria: 0,
        interesMora: 0,
        saldoAFavorAplicado: 0,
        total: ordinaria,
        estado: "enviada",
        generadaEl: p.generadaEl,
        enviadaEl: p.enviadaEl,
      });
    }

    // Interés al generar Diciembre sobre lo vencido.
    let interes = 0;
    if (enMoraDos.has(u.id)) {
      interes =
        interesSimple(ordinaria, oct.fechaLimite, dic.generadaEl) +
        interesSimple(ordinaria, nov.fechaLimite, dic.generadaEl);
    } else if (enMoraUna.has(u.id)) {
      interes = interesSimple(ordinaria, nov.fechaLimite, dic.generadaEl);
    } else if (u.id === ABONO_PARCIAL) {
      interes = interesSimple(ordinaria - MONTO_ABONO, nov.fechaLimite, dic.generadaEl);
    }

    const extraordinaria = Math.round(
      (coeficienteTotal(u) / 100) * EXTRAORDINARIA_DICIEMBRE.totalConjunto,
    );
    const saldoAFavor = u.id === SALDO_A_FAVOR ? MONTO_EXTRA : 0;

    cuotas.push({
      id: idCuota(u.id, dic.periodo),
      unidadId: u.id,
      periodo: dic.periodo,
      fechaLimite: dic.fechaLimite,
      valorBase: base,
      valorParqueadero: parqueadero,
      valorDeposito: deposito,
      valorExtraordinaria: extraordinaria,
      interesMora: interes,
      saldoAFavorAplicado: saldoAFavor,
      total: ordinaria + extraordinaria + interes - saldoAFavor,
      estado: "enviada",
      generadaEl: dic.generadaEl,
      enviadaEl: dic.enviadaEl,
    });
  }
  return cuotas;
}

export const cuotas: Cuota[] = crearCuotas();

/** Las cuotas del mes actual (Diciembre de 2026). */
export const cuotasDelMes: Cuota[] = cuotas.filter((c) => c.periodo === PERIODO_ACTUAL);

export function cuotasDeUnidad(unidadId: string): Cuota[] {
  return cuotas
    .filter((c) => c.unidadId === unidadId && c.estado !== "anulada")
    .sort((a, b) => a.periodo.localeCompare(b.periodo));
}

export function cuotaId(unidadId: string, periodo: Periodo): string {
  return idCuota(unidadId, periodo);
}
