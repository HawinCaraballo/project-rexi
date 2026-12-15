import type { DiaSemana, EstadoQR, Visita } from "@/data";
import type { Visit, VisitGroup, VisitStatus } from "@/modules/visitors/types";
import type { Grupo } from "./visitas";

/** Estado del backend ↔ estado del prototipo. */
export const aEstadoQR: Record<VisitStatus, EstadoQR> = {
  valid: "vigente",
  notYetValid: "aun_no_vigente",
  outsideHours: "fuera_de_horario",
  expired: "vencido",
  cancelled: "cancelado",
};

export const aGrupo: Record<VisitGroup, Grupo> = { upcoming: "proximos", inside: "adentro", frequent: "frecuentes", expired: "vencidos" };
export const deGrupo: Record<Grupo, VisitGroup> = { proximos: "upcoming", adentro: "inside", frecuentes: "frequent", vencidos: "expired" };

const HORA = 3600_000;

/** Fecha ISO con la zona de Bogotá (-05:00), como los datos del prototipo: así `vigencia` compara días de Bogotá. */
export const enBogota = (iso: string | number) => `${new Date(new Date(iso).getTime() - 5 * HORA).toISOString().slice(0, 19)}-05:00`;

/** Hoy (AAAA-MM-DD) en Bogotá. */
export const hoyBogota = () => enBogota(Date.now()).slice(0, 10);

/** La visita de la API con la forma del prototipo, para reutilizar `vigencia`, la tabla y la tarjeta del QR. */
export function aVisita(v: Visit): Visita {
  return {
    id: v.id,
    conjuntoId: "",
    unidadId: "",
    residenteId: "",
    tipo: v.kind === "oneTime" ? "puntual" : "frecuente",
    nombreVisitante: v.visitorName,
    documentoVisitante: v.visitorDocument ?? undefined,
    placa: v.plate ?? undefined,
    codigoQR: v.qrToken,
    codigoCorto: v.shortCode,
    inicio: enBogota(v.startsAt),
    fin: v.endsAt ? enBogota(v.endsAt) : undefined,
    franja: v.kind === "frequent" && v.from && v.to ? { dias: v.days as DiaSemana[], desde: v.from, hasta: v.to, fechaFin: v.endDate ?? undefined } : undefined,
    cancelada: v.status === "cancelled",
    entrada: v.enteredAt ? enBogota(v.enteredAt) : undefined,
    salida: v.exitedAt ? enBogota(v.exitedAt) : undefined,
  };
}
