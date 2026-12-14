import { coeficientesCuadran, conjunto, unidades } from "@/data";

export type EstadoConjunto = "listo" | "sin-estructura" | "coeficientes";

export type MiConjunto = { id: string; nombre: string; ciudad: string; unidades: number; estado: EstadoConjunto };

/**
 * Supuesto del wireframe: la administradora maneja tres conjuntos. El primero sale de los datos
 * de ejemplo; los otros dos son inventados para ver los estados de la estructura.
 */
export const misConjuntos: MiConjunto[] = [
  { id: conjunto.id, nombre: conjunto.nombre, ciudad: conjunto.ciudad, unidades: unidades.length, estado: coeficientesCuadran() ? "listo" : "coeficientes" },
  { id: "conj-ribera", nombre: "Conjunto Residencial Altos de la Ribera", ciudad: "Montería", unidades: 96, estado: "coeficientes" },
  { id: "conj-palma", nombre: "Edificio Palma Real", ciudad: "Cereté", unidades: 0, estado: "sin-estructura" },
];

export const textoEstadoConjunto: Record<EstadoConjunto, string> = {
  listo: "Listo para cobrar",
  "sin-estructura": "Sin torres ni unidades",
  coeficientes: "Coeficientes por cuadrar",
};

/** A qué estado de la estructura lleva «Entrar» en el wireframe. */
export const destino: Record<EstadoConjunto, string> = {
  listo: "/administradora/estructura",
  "sin-estructura": "/administradora/estructura?estado=vacio",
  coeficientes: "/administradora/estructura?estado=descuadre",
};
