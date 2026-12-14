/**
 * Conjunto de ejemplo: 2 torres, 5 pisos, 4 apartamentos por piso = 40 unidades.
 * Todo es inventado (nombre, NIT, dirección, presupuesto).
 *
 * Coeficientes por área privada (F1):
 * - apartamentos 01 y 04 = 72 m² → 72 / 2.560 = 2,8125 %
 * - apartamentos 02 y 03 = 56 m² → 56 / 2.560 = 2,1875 %
 * 20 × 2,8125 + 20 × 2,1875 = 100 % exacto.
 *
 * En este conjunto los parqueaderos y depósitos son bienes comunes de uso
 * exclusivo, sin coeficiente propio: por eso sus coeficientes van en 0.
 */
import type { Conjunto, Torre, Unidad } from "./tipos";

/** "Ahora" fijo del prototipo, para que los estados no cambien con el reloj. */
export const AHORA = "2026-12-11T10:00:00-05:00";

export const conjunto: Conjunto = {
  id: "conj-mirador",
  nombre: "Conjunto Residencial Mirador del Sinú",
  nit: "900.000.001-0",
  direccion: "Calle 00 # 00-00",
  ciudad: "Montería",
  metodoCuota: "coeficiente",
  presupuestoAnual: 307_200_000,
  diaLimitePago: 15,
  reglas: {
    bloquearReservasPorMora: true,
    bloquearVisitantesPorMora: false,
    mostrarNotaMoraEnPorteria: false,
    cuotasVencidasParaBloqueo: 2,
    diasAvisoPrevioBloqueo: 5,
    // Supuesto para el prototipo: el tope legal lo confirma el abogado (Ley 675, art. 30).
    tasaInteresMoraMensual: 1.5,
    duracionMaximaVisitaHoras: 24,
    cupoParqueaderoVisitantes: 6,
    exigirDocumentoVisitante: false,
  },
};

export const torres: Torre[] = [
  { id: "torre-a", conjuntoId: conjunto.id, nombre: "Torre A", pisos: 5 },
  { id: "torre-b", conjuntoId: conjunto.id, nombre: "Torre B", pisos: 5 },
];

const AREA_ESQUINERO = 72;
const AREA_INTERIOR = 56;
const AREA_TOTAL = 2_560;

function crearUnidades(): Unidad[] {
  const unidades: Unidad[] = [];
  for (const torre of torres) {
    const letra = torre.nombre.slice(-1);
    for (let piso = 1; piso <= torre.pisos; piso++) {
      for (let apto = 1; apto <= 4; apto++) {
        const numero = `${piso}0${apto}`;
        const area = apto === 1 || apto === 4 ? AREA_ESQUINERO : AREA_INTERIOR;
        const id = `${letra}-${numero}`;
        // Supuesto: B-502 no tiene parqueadero asignado (caso de alerta en vehículos y portería).
        const sinParqueadero = id === "B-502";
        unidades.push({
          id,
          torreId: torre.id,
          numero,
          piso,
          areaM2: area,
          coeficiente: (area / AREA_TOTAL) * 100,
          coeficienteParqueadero: 0,
          coeficienteDeposito: 0,
          parqueaderosAsignados: sinParqueadero ? 0 : 1,
          parqueaderos: sinParqueadero ? [] : [`P-${id}`],
          deposito: apto === 1 ? `D-${id}` : undefined,
        });
      }
    }
  }
  return unidades;
}

export const unidades: Unidad[] = crearUnidades();

/** Tolerancia de redondeo de F1 (corrección H10): 99,99 % – 100,01 %. */
export const TOLERANCIA_COEFICIENTES = { minimo: 99.99, maximo: 100.01 } as const;

export function sumaCoeficientes(lista: Unidad[] = unidades): number {
  return lista.reduce(
    (suma, u) => suma + u.coeficiente + u.coeficienteParqueadero + u.coeficienteDeposito,
    0,
  );
}

export function coeficientesCuadran(lista: Unidad[] = unidades): boolean {
  const suma = sumaCoeficientes(lista);
  return suma >= TOLERANCIA_COEFICIENTES.minimo && suma <= TOLERANCIA_COEFICIENTES.maximo;
}

export function unidadPorId(id: string): Unidad | undefined {
  return unidades.find((u) => u.id === id);
}
