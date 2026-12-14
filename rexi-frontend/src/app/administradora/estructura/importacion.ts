import { TOLERANCIA_COEFICIENTES, torres, unidades, type Unidad } from "@/data";

/**
 * Archivos de ejemplo de la importación (F1). Todo sale de las 40 unidades de los datos de
 * ejemplo; cada escenario cambia algunas filas para mostrar un caso del flujo.
 */
export type Escenario =
  | "con-errores"
  | "sin-errores"
  | "descuadre"
  | "reimportacion"
  | "ilegible"
  | "retomar"
  // Estados que faltaban (edge-cases.md): avance largo (E3), conexión caída, error al confirmar (E1),
  // sin respuesta al confirmar (E2) y conjunto con cuota fija.
  | "archivo-grande"
  | "conexion"
  | "error-accion"
  | "sin-respuesta"
  | "cuota-fija";

export type FilaValida = {
  fila: number;
  unidad: Unidad;
  /** Cómo venía el coeficiente en el archivo, si se escribió como decimal (0,028125). */
  leidoDe?: string;
  /** Con cuota fija, la fila puede venir sin coeficiente. */
  sinCoeficiente?: boolean;
};
export type FilaError = { fila: number; torre: string; numero: string; motivo: string };
export type Cambio = { unidad: string; que: string };

export type Lectura = {
  archivo: string;
  nuevas: FilaValida[];
  actualizar: Cambio[];
  sinCambios: number;
  errores: FilaError[];
  torresNuevas: number;
  /** Unidades del sistema que no vienen en el archivo: no se borran. */
  faltanEnArchivo: string[];
  /** Suma de coeficientes de la estructura como quedaría al confirmar. */
  suma: number;
};

const torreDe = (u: Unidad) => torres.find((t) => t.id === u.torreId)!.nombre;
const decimal = (n: number) => (n / 100).toLocaleString("es-CO", { maximumFractionDigits: 6 });
const sumar = (l: Unidad[]) => l.reduce((s, u) => s + u.coeficiente + u.coeficienteParqueadero + u.coeficienteDeposito, 0);

/** La Torre B viene con los coeficientes en decimal (0,028125); la Torre A, en porcentaje. */
function filas(lista: Unidad[]): FilaValida[] {
  return lista.map((u, i) => ({ fila: i + 2, unidad: u, leidoDe: u.torreId === "torre-b" ? decimal(u.coeficiente) : undefined }));
}

export function leer(escenario: Escenario): Lectura {
  const base = { archivo: "estructura-mirador.xlsx", actualizar: [], sinCambios: 0, faltanEnArchivo: [], torresNuevas: torres.length };

  if (escenario === "reimportacion") {
    const cambios: Cambio[] = ["A-201", "A-301", "A-401"].map((u) => ({ unidad: u, que: "Parqueaderos: 1 a 2" }));
    return {
      ...base,
      archivo: "estructura-mirador-2027.xlsx",
      nuevas: [],
      actualizar: cambios,
      sinCambios: unidades.length - cambios.length - 1,
      errores: [],
      torresNuevas: 0,
      faltanEnArchivo: ["B-504"],
      // Lo que falta en el archivo se queda como está: la suma no cambia.
      suma: sumar(unidades),
    };
  }

  if (escenario === "descuadre") {
    const lista = unidades.map((u) => (u.id === "A-102" ? { ...u, coeficiente: u.coeficiente - 0.2 } : u));
    return { ...base, nuevas: filas(lista), errores: [], suma: sumar(lista) };
  }

  if (escenario === "error-accion" || escenario === "sin-respuesta" || escenario === "conexion" || escenario === "archivo-grande") return leer("sin-errores");

  // Cuota fija: el coeficiente es opcional. Supuesto: la Torre B viene sin coeficiente y la suma no se valida.
  if (escenario === "cuota-fija") return { ...base, nuevas: filas(unidades).map((f) => (f.unidad.torreId === "torre-b" ? { ...f, leidoDe: undefined, sinCoeficiente: true } : f)), errores: [], suma: sumar(unidades) };

  if (escenario === "sin-errores") return { ...base, nuevas: filas(unidades), errores: [], suma: sumar(unidades) };

  // Con errores: la 101 de la Torre A viene dos veces y a la última fila le falta el coeficiente.
  const validas = unidades.filter((u) => u.id !== "A-101");
  const ultima = unidades.length + 2;
  return {
    ...base,
    nuevas: filas(validas).map((f, i) => ({ ...f, fila: i + 3 })),
    errores: [
      { fila: 2, torre: "Torre A", numero: "101", motivo: "Unidad 101 repetida en la Torre A" },
      { fila: ultima, torre: "Torre A", numero: "101", motivo: "Unidad 101 repetida en la Torre A" },
      { fila: ultima + 1, torre: "Torre B", numero: "506", motivo: "Falta el coeficiente" },
    ],
    suma: sumar(validas),
  };
}

export const cuadra = (suma: number) => suma >= TOLERANCIA_COEFICIENTES.minimo && suma <= TOLERANCIA_COEFICIENTES.maximo;

export { torreDe };

/** Columnas de la plantilla (F1). */
export const columnasPlantilla = [
  { columna: "Torre", obligatoria: "Sí", regla: "Si no existe, se crea" },
  { columna: "Número de unidad", obligatoria: "Sí", regla: "Única dentro de la torre" },
  { columna: "Piso", obligatoria: "No", regla: "Número" },
  { columna: "Área (m²)", obligatoria: "No", regla: "Número positivo" },
  { columna: "Coeficiente", obligatoria: "Si la cuota es por coeficiente", regla: "Decimal o porcentaje: 0,028125 o 2,8125 %" },
  { columna: "Coeficiente del parqueadero", obligatoria: "No", regla: "Solo si el parqueadero tiene coeficiente propio" },
  { columna: "Coeficiente del depósito", obligatoria: "No", regla: "Solo si el depósito tiene coeficiente propio" },
  { columna: "Parqueaderos asignados", obligatoria: "No", regla: "Entero; 0 si no tiene" },
  { columna: "Identificación del parqueadero", obligatoria: "No", regla: "Separados por coma: P-12, P-13" },
  { columna: "Depósito", obligatoria: "No", regla: "Texto" },
  { columna: "Presupuesto anual (hoja «Conjunto»)", obligatoria: "Si la cuota es por coeficiente", regla: "El aprobado por la asamblea, en pesos" },
];
