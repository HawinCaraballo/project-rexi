import type {
  Categoria,
  EstadoPqrs,
  Evento,
  TipoPqrs,
} from "@/app/[locale]/residente/pqrs/datos";

/** E08 PQRS (A6 y C5). El servidor calcula el plazo con días hábiles y festivos de Colombia. */
export type PqrsType = "petition" | "complaint" | "claim" | "suggestion";
export type PqrsCategory =
  "noise" | "maintenance" | "security" | "billing" | "other";
export type PqrsStatus = "received" | "inProgress" | "answered" | "closed";
export type PqrsEventKind = "filed" | "note" | "answer" | "reopened" | "closed";
export type PqrsClosure = "resident" | "automatic" | "contractEnded";

export interface PqrsDeadline {
  state: "onTime" | "dueSoon" | "overdue";
  due: string;
  left: number;
}

export interface PqrsRow {
  id: string;
  number: string;
  unit: string;
  type: PqrsType;
  category: PqrsCategory;
  status: PqrsStatus;
  reopened: boolean;
  createdAt: string;
  /** Solo si está por responder. */
  deadline: PqrsDeadline | null;
  /** Solo si está respondida: el día que se cierra sola. */
  autoCloseOn: string | null;
  responsible: string | null;
}

export interface PqrsEvent {
  at: string;
  kind: PqrsEventKind;
  by: string;
  text: string | null;
}

export interface PqrsDetail extends Omit<PqrsRow, "responsible"> {
  author: string;
  text: string;
  linkedTo: string | null;
  closure: PqrsClosure | null;
  closedAt: string | null;
  events: PqrsEvent[];
}

export interface FiledPqrs {
  id: string;
  number: string;
  due: string;
}

export interface FilePqrsInput {
  type: PqrsType | null;
  category: PqrsCategory | null;
  text: string;
  linkedToId?: string;
}

/** Los textos del prototipo están en español; estas tablas traducen los valores de la API. */
export const tipoDe: Record<PqrsType, TipoPqrs> = {
  petition: "peticion",
  complaint: "queja",
  claim: "reclamo",
  suggestion: "sugerencia",
};
export const categoriaDe: Record<PqrsCategory, Categoria> = {
  noise: "ruido",
  maintenance: "mantenimiento",
  security: "seguridad",
  billing: "cobro",
  other: "otro",
};
export const estadoDe: Record<PqrsStatus, EstadoPqrs> = {
  received: "recibida",
  inProgress: "en_tramite",
  answered: "respondida",
  closed: "cerrada",
};
const eventoDe: Record<PqrsEventKind, Evento["tipo"]> = {
  filed: "radicada",
  note: "nota",
  answer: "respuesta",
  reopened: "reabierta",
  closed: "cerrada",
};

export const tipoApi = Object.fromEntries(
  Object.entries(tipoDe).map(([k, v]) => [v, k]),
) as Record<TipoPqrs, PqrsType>;
export const categoriaApi = Object.fromEntries(
  Object.entries(categoriaDe).map(([k, v]) => [v, k]),
) as Record<Categoria, PqrsCategory>;

export const eventos = (p: PqrsDetail): Evento[] =>
  p.events.map((e) => ({
    fecha: e.at,
    tipo: eventoDe[e.kind],
    por: e.by,
    texto: e.text ?? undefined,
  }));

export const pendienteApi = (p: { status: PqrsStatus }) =>
  p.status === "received" || p.status === "inProgress";

/** «Venció el 7 dic», «Vence hoy», «Queda 1 día hábil», «Quedan 14 días hábiles». */
export function textoPlazoApi(
  d: PqrsDeadline,
  fecha: (iso: string) => string,
): string {
  if (d.state === "overdue") return `Venció el ${fecha(d.due)}`;
  if (d.left === 0) return "Vence hoy";
  return d.left === 1 ? "Queda 1 día hábil" : `Quedan ${d.left} días hábiles`;
}
