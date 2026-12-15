import { AHORA, conjunto, estadoQR, estaAdentro, visitas, type Visita } from "@/data";
import { fechaCorta, horaCorta } from "@/lib/fechas";

/**
 * Supuesto del wireframe: «Mis visitantes» muestra todas las visitas de ejemplo del conjunto
 * como si fueran de una sola unidad, para ver todos los estados en una pantalla.
 */
export const misVisitasDe = (lista: Visita[]) => lista.filter((v) => v.conjuntoId === conjunto.id);
/** Las de ejemplo (semilla): sirven para las rutas estáticas. En pantalla se usan las del almacén. */
export const misVisitas = misVisitasDe(visitas);

/** Sin O, 0, I ni 1, que se confunden al dictarlos en portería. */
const LETRAS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

/** Código corto de 6 caracteres que no usa ninguna otra visita. */
export function codigoCortoNuevo(lista: Visita[]): string {
  const usados = new Set(lista.map((v) => v.codigoCorto));
  for (;;) {
    const c = Array.from({ length: 6 }, () => LETRAS[Math.floor(Math.random() * LETRAS.length)]).join("");
    if (!usados.has(c)) return c;
  }
}

export type Grupo = "proximos" | "adentro" | "frecuentes" | "vencidos";

export function grupo(v: Visita): Grupo {
  const e = estadoQR(v, AHORA);
  if (estaAdentro(v)) return "adentro";
  if (e === "vencido" || e === "cancelado") return "vencidos";
  return v.tipo === "frecuente" ? "frecuentes" : "proximos";
}

const dias = ["Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb"];

/** «Hoy, 09:00 a 18:00» o «Lun a Vie, 07:00 a 17:00». `hoy`: AAAA-MM-DD en Bogotá (con API, el día real). */
export function vigencia(v: Visita, hoy: string = AHORA.slice(0, 10)): string {
  if (v.franja) {
    const d = v.franja.dias;
    const seguidos = d.every((x, i) => i === 0 || x === d[i - 1] + 1);
    const nombres = seguidos && d.length > 2 ? `${dias[d[0]]} a ${dias[d.at(-1)!]}` : d.map((x) => dias[x]).join(", ");
    return `${nombres}, ${v.franja.desde} a ${v.franja.hasta}${v.franja.fechaFin ? `, hasta el ${fechaCorta(v.franja.fechaFin)}` : ""}`;
  }
  const dia = (iso: string) => (iso.slice(0, 10) === hoy ? "hoy" : fechaCorta(iso));
  const inicio = `${dia(v.inicio)}, ${horaCorta(v.inicio)}`;
  const otroDia = v.fin && v.fin.slice(0, 10) !== v.inicio.slice(0, 10);
  const fin = v.fin ? (otroDia ? `${dia(v.fin)}, ${horaCorta(v.fin)}` : horaCorta(v.fin)) : "";
  return `${inicio.charAt(0).toUpperCase()}${inicio.slice(1)} a ${fin}`;
}

export const textoEstado: Record<ReturnType<typeof estadoQR>, string> = {
  vigente: "Vigente",
  aun_no_vigente: "Aún no vigente",
  fuera_de_horario: "Fuera de horario",
  vencido: "Vencido",
  cancelado: "Cancelado",
  otro_conjunto: "Otro conjunto",
};
