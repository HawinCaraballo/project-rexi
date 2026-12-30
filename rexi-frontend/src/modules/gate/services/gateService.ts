import { apiClient } from "@/services/api";
import type { GateAlert, GateEvent, GateInside, GateMatch, GateMatchType, GateSearch, GateSummary, GateUnit, GateUnitOption } from "../types";

/** Pasado este tiempo, portería ofrece la lista descargada (CU-1.05.12) o guarda el registro en el equipo. */
const PORTERIA = { timeout: 10_000 };

/** Superficie B, portería (E05). El conjunto sale del token del vigilante. */
export const gateService = {
  search: (q: string) => apiClient.get<GateSearch>("/gate/search", { params: { q }, ...PORTERIA }).then((r) => r.data),
  match: (type: GateMatchType, id: string) => apiClient.get<GateMatch>(`/gate/${type === "vehicle" ? "vehicles" : type === "visit" ? "visits" : "residents"}/${id}`).then((r) => r.data),
  /** CU-1.05.03 «Dice ser residente»: el resultado si el documento está en la unidad. */
  verify: (unitId: string | null, document: string) =>
    apiClient.post<{ found: boolean; match: GateMatch | null }>("/gate/verify-resident", { unitId, document }).then((r) => r.data),
  units: () => apiClient.get<GateUnitOption[]>("/gate/units").then((r) => r.data),
  unit: (id: string) => apiClient.get<GateUnit>(`/gate/units/${id}`).then((r) => r.data),
  summary: () => apiClient.get<GateSummary>("/gate/summary").then((r) => r.data),
  alerts: () => apiClient.get<GateAlert[]>("/gate/alerts").then((r) => r.data),
  /** Lo de hoy o, con `turno`, lo registrado desde que quien ingresó recibió el suyo. */
  log: (turno = false) => apiClient.get<GateEvent[]>("/gate/log", { params: turno ? { shift: true } : undefined }).then((r) => r.data),
  /** `localId`: si la respuesta se pierde, el equipo lo sube otra vez con el mismo id y no se duplica. */
  move: (entry: boolean, type: GateMatchType, id: string, localId: string) => apiClient.post<GateEvent>(entry ? "/gate/entries" : "/gate/exits", { type, id, localId }, PORTERIA).then((r) => r.data),
  deny: (body: { name?: string; unitId?: string | null; note?: string | null; localId: string }) => apiClient.post<GateEvent>("/gate/denials", body, PORTERIA).then((r) => r.data),
  emergency: (body: { unitId: string; name?: string; reason: string; localId: string }) => apiClient.post<GateEvent>("/gate/emergencies", body, PORTERIA).then((r) => r.data),
  quick: (body: { unitId: string; visitorName: string; plate?: string; durationHours: number; localId: string }) => apiClient.post<GateEvent>("/gate/quick-visits", body, PORTERIA).then((r) => r.data),
  inside: () => apiClient.get<GateInside[]>("/gate/inside").then((r) => r.data),
  correct: (body: { eventId: string; kind: "void" | "time"; time?: string; reason: string }) => apiClient.post<GateEvent>("/gate/corrections", body).then((r) => r.data),
  undo: (id: string) => apiClient.post(`/gate/events/${id}/undo`).then(() => undefined),
};
