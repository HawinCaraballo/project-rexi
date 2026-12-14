/**
 * F8b · PQRS (C5 y A6). Todo es inventado: números, textos, fechas y respuestas.
 * Privada: solo la ven el residente y la administración. No es anónima: queda a nombre de la unidad.
 */
import { AHORA, residentePrincipal, residentesDeUnidad } from "@/data";
import { fechaCorta } from "@/lib/fechas";

export type TipoPqrs = "peticion" | "queja" | "reclamo" | "sugerencia";
export type Categoria = "ruido" | "mantenimiento" | "seguridad" | "cobro" | "otro";
export type EstadoPqrs = "recibida" | "en_tramite" | "respondida" | "cerrada";

export type Evento = {
  fecha: string;
  tipo: "radicada" | "nota" | "respuesta" | "reabierta" | "cerrada";
  /** Quién lo hizo. Con varias administradoras, la bandeja muestra quién respondió (F8). */
  por: string;
  texto?: string;
};

export type Pqrs = {
  id: string;
  numero: string;
  unidadId: string;
  autor: string;
  tipo: TipoPqrs;
  categoria: Categoria;
  texto: string;
  foto?: string;
  creada: string;
  estado: EstadoPqrs;
  /** Se reabre una sola vez (F8). */
  reabierta: boolean;
  /** Si se creó porque la anterior ya se había reabierto. */
  enlazadaA?: string;
  historial: Evento[];
};

/** Supuesto: 15 días hábiles, configurable en A8. El plazo legal se confirma con el abogado. */
export const PLAZO_HABILES = 15;
export const ALERTA_HABILES = 10;
/** Días calendario para el cierre automático si el residente no reabre. */
export const CIERRE_DIAS = 5;

export const textoTipo: Record<TipoPqrs, string> = { peticion: "Petición", queja: "Queja", reclamo: "Reclamo", sugerencia: "Sugerencia" };
export const ayudaTipo: Record<TipoPqrs, string> = {
  peticion: "Pides algo, como una reparación o un documento",
  queja: "Algo te molesta, como el ruido o el trato",
  reclamo: "Algo no se cumplió, como un cobro o un servicio",
  sugerencia: "Una idea para mejorar el conjunto",
};
export const textoCategoria: Record<Categoria, string> = { ruido: "Ruido", mantenimiento: "Mantenimiento", seguridad: "Seguridad", cobro: "Cobro", otro: "Otro" };
export const textoEstado: Record<EstadoPqrs, string> = { recibida: "Recibida", en_tramite: "En trámite", respondida: "Respondida", cerrada: "Cerrada" };

const ADMIN_1 = "Carolina Ruiz";
const ADMIN_2 = "Andrés Lora";
const yo = residentePrincipal("A-103").nombre;
const de = (u: string) => residentePrincipal(u).nombre;
const arrendatarioDe = (u: string) => residentesDeUnidad(u).find((r) => r.rol === "arrendatario")!.nombre;

export const pqrsIniciales: Pqrs[] = [
  {
    id: "pqrs-39", numero: "PQRS-2026-039", unidadId: "A-102", autor: de("A-102"), tipo: "reclamo", categoria: "mantenimiento", enlazadaA: "PQRS-2026-019",
    texto: "La humedad en la pared del baño volvió después del arreglo de Octubre.",
    creada: "2026-12-02T18:20:00-05:00", estado: "recibida", reabierta: false,
    historial: [{ fecha: "2026-12-02T18:20:00-05:00", tipo: "radicada", por: de("A-102") }],
  },
  {
    // F8: la PQRS de un arrendatario se cierra sola con la cuenta. El historial queda en la unidad.
    id: "pqrs-25", numero: "PQRS-2026-025", unidadId: "B-203", autor: arrendatarioDe("B-203"), tipo: "peticion", categoria: "otro",
    texto: "Necesito un certificado de residencia para un trámite.",
    creada: "2026-10-28T09:00:00-05:00", estado: "cerrada", reabierta: false,
    historial: [
      { fecha: "2026-10-28T09:00:00-05:00", tipo: "radicada", por: arrendatarioDe("B-203") },
      { fecha: "2026-10-30T23:59:00-05:00", tipo: "cerrada", por: "Cierre por fin de contrato" },
    ],
  },
  {
    id: "pqrs-41", numero: "PQRS-2026-041", unidadId: "A-103", autor: yo, tipo: "queja", categoria: "ruido",
    texto: "Desde hace dos semanas hay música alta después de las 23:00 los fines de semana, del piso de arriba.",
    creada: "2026-12-09T21:30:00-05:00", estado: "recibida", reabierta: false,
    historial: [{ fecha: "2026-12-09T21:30:00-05:00", tipo: "radicada", por: yo }],
  },
  {
    id: "pqrs-36", numero: "PQRS-2026-036", unidadId: "A-103", autor: yo, tipo: "peticion", categoria: "mantenimiento",
    texto: "La lámpara del pasillo del primer piso de la Torre A está fundida.",
    creada: "2026-11-24T08:10:00-05:00", estado: "respondida", reabierta: false,
    historial: [
      { fecha: "2026-11-24T08:10:00-05:00", tipo: "radicada", por: yo },
      { fecha: "2026-11-26T10:00:00-05:00", tipo: "nota", por: ADMIN_1, texto: "Ya pedimos el repuesto al proveedor." },
      { fecha: "2026-12-09T15:00:00-05:00", tipo: "respuesta", por: ADMIN_2, texto: "Cambiamos la lámpara el 9 de Diciembre. Gracias por avisar." },
    ],
  },
  {
    id: "pqrs-30", numero: "PQRS-2026-030", unidadId: "A-103", autor: yo, tipo: "reclamo", categoria: "cobro",
    texto: "En la cuota de Octubre me cobraron el parqueadero dos veces.",
    creada: "2026-11-05T09:00:00-05:00", estado: "en_tramite", reabierta: true,
    historial: [
      { fecha: "2026-11-05T09:00:00-05:00", tipo: "radicada", por: yo },
      { fecha: "2026-11-12T11:00:00-05:00", tipo: "respuesta", por: ADMIN_1, texto: "Revisamos y el cobro es correcto: son dos parqueaderos asignados." },
      { fecha: "2026-11-14T19:00:00-05:00", tipo: "reabierta", por: yo, texto: "Solo tengo un parqueadero. El segundo es de la unidad A-104." },
      { fecha: "2026-11-18T09:30:00-05:00", tipo: "nota", por: ADMIN_1, texto: "Lo estamos revisando con el contador." },
    ],
  },
  {
    id: "pqrs-22", numero: "PQRS-2026-022", unidadId: "A-103", autor: yo, tipo: "sugerencia", categoria: "otro",
    texto: "Sería útil un bicicletero cubierto cerca de la portería.",
    creada: "2026-10-14T18:00:00-05:00", estado: "cerrada", reabierta: false,
    historial: [
      { fecha: "2026-10-14T18:00:00-05:00", tipo: "radicada", por: yo },
      { fecha: "2026-10-20T10:00:00-05:00", tipo: "respuesta", por: ADMIN_1, texto: "Lo llevamos al consejo. Queda en el presupuesto de 2027." },
      { fecha: "2026-10-25T10:00:00-05:00", tipo: "cerrada", por: "Cierre automático" },
    ],
  },
  {
    id: "pqrs-28", numero: "PQRS-2026-028", unidadId: "B-302", autor: de("B-302"), tipo: "peticion", categoria: "mantenimiento",
    texto: "Hay una filtración en el techo del parqueadero, sobre el puesto 18.",
    creada: "2026-11-13T07:40:00-05:00", estado: "recibida", reabierta: false,
    historial: [{ fecha: "2026-11-13T07:40:00-05:00", tipo: "radicada", por: de("B-302") }],
  },
  {
    id: "pqrs-33", numero: "PQRS-2026-033", unidadId: "B-201", autor: de("B-201"), tipo: "queja", categoria: "seguridad",
    texto: "La puerta peatonal queda abierta de noche porque el brazo hidráulico está dañado.",
    creada: "2026-11-20T22:15:00-05:00", estado: "en_tramite", reabierta: false,
    historial: [
      { fecha: "2026-11-20T22:15:00-05:00", tipo: "radicada", por: de("B-201") },
      { fecha: "2026-11-24T09:00:00-05:00", tipo: "nota", por: ADMIN_2, texto: "Pedimos cotización para cambiar el brazo." },
    ],
  },
  {
    id: "pqrs-35", numero: "PQRS-2026-035", unidadId: "B-104", autor: de("B-104"), tipo: "queja", categoria: "ruido",
    texto: "El perro de un vecino ladra toda la mañana cuando quedan solos.",
    creada: "2026-11-23T08:00:00-05:00", estado: "recibida", reabierta: false,
    historial: [{ fecha: "2026-11-23T08:00:00-05:00", tipo: "radicada", por: de("B-104") }],
  },
  {
    id: "pqrs-40", numero: "PQRS-2026-040", unidadId: "A-204", autor: de("A-204"), tipo: "peticion", categoria: "otro",
    texto: "Necesito el paz y salvo para vender el apartamento.",
    creada: "2026-12-10T12:00:00-05:00", estado: "recibida", reabierta: false,
    historial: [{ fecha: "2026-12-10T12:00:00-05:00", tipo: "radicada", por: de("A-204") }],
  },
  {
    id: "pqrs-38", numero: "PQRS-2026-038", unidadId: "B-402", autor: de("B-402"), tipo: "reclamo", categoria: "cobro",
    texto: "No me aplicaron el pago de Noviembre.",
    creada: "2026-12-01T10:00:00-05:00", estado: "respondida", reabierta: false,
    historial: [
      { fecha: "2026-12-01T10:00:00-05:00", tipo: "radicada", por: de("B-402") },
      { fecha: "2026-12-08T16:00:00-05:00", tipo: "respuesta", por: ADMIN_2, texto: "Ya quedó aplicado. Puedes verlo en Mi cuenta." },
    ],
  },
];

export const pqrsPorId = (id: string) => pqrsIniciales.find((p) => p.id === id);

/**
 * Festivos de Colombia del periodo del prototipo (Ley 51 de 1983, con traslado al Lunes).
 * Supuesto: en el producto sale de un calendario mantenido en el servidor.
 */
export const FESTIVOS = ["2026-11-02", "2026-11-16", "2026-12-08", "2026-12-25", "2027-01-01", "2027-01-11", "2027-03-22"];

/** Fecha en Bogotá como día UTC, para que el resultado no dependa de la zona del equipo. */
const dia = (iso: string) => new Date(`${new Date(iso).toLocaleDateString("en-CA", { timeZone: "America/Bogota" })}T00:00:00Z`);
const iso = (d: Date) => d.toISOString().slice(0, 10);
const esHabil = (d: Date) => d.getUTCDay() !== 0 && d.getUTCDay() !== 6 && !FESTIVOS.includes(iso(d));

/** Días hábiles entre dos fechas: sin sábados, domingos ni festivos. */
export function habilesEntre(desde: string, hasta: string): number {
  const a = dia(desde);
  const b = dia(hasta);
  let n = 0;
  while (a < b) {
    a.setUTCDate(a.getUTCDate() + 1);
    if (esHabil(a)) n++;
  }
  return n;
}

export function sumarHabiles(desde: string, n: number): string {
  const d = dia(desde);
  let k = 0;
  while (k < n) {
    d.setUTCDate(d.getUTCDate() + 1);
    if (esHabil(d)) k++;
  }
  return iso(d);
}

/** Pendiente de la administración: recibida o en trámite. */
export const pendiente = (p: Pqrs) => p.estado === "recibida" || p.estado === "en_tramite";

export type Plazo = "a_tiempo" | "por_vencer" | "vencida";

/** Desde cuándo corre el plazo: al reabrirse empieza uno nuevo (propuesta, por validar en F8). */
export const inicioPlazo = (p: Pqrs) => p.historial.findLast((e) => e.tipo === "reabierta")?.fecha ?? p.creada;

export function plazo(p: Pqrs): { estado: Plazo; vence: string; quedan: number } {
  const desde = inicioPlazo(p);
  const vence = sumarHabiles(desde, PLAZO_HABILES);
  const usados = habilesEntre(desde, AHORA);
  const quedan = PLAZO_HABILES - usados;
  return { estado: quedan < 0 ? "vencida" : usados >= ALERTA_HABILES ? "por_vencer" : "a_tiempo", vence, quedan };
}

export function textoPlazo(p: Pqrs): string {
  const { estado, vence, quedan } = plazo(p);
  if (estado === "vencida") return `Venció el ${fechaCorta(vence)}`;
  if (quedan === 0) return "Vence hoy";
  return `${quedan === 1 ? "Queda 1 día hábil" : `Quedan ${quedan} días hábiles`}`;
}

/** Respondida: se cierra sola a los 5 días si no se reabre. */
export function cierreAutomatico(p: Pqrs): string | undefined {
  const r = p.historial.findLast((e) => e.tipo === "respuesta");
  if (p.estado !== "respondida" || !r) return undefined;
  const d = dia(r.fecha);
  d.setUTCDate(d.getUTCDate() + CIERRE_DIAS);
  return iso(d);
}

export const quienRespondio = (p: Pqrs) => p.historial.findLast((e) => e.tipo === "respuesta" || e.tipo === "nota")?.por;

export const SIGUIENTE_NUMERO = "PQRS-2026-042";
