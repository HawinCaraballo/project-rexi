import { apiClient } from "@/services/api";
import type { IncidentCategory, IncidentDetail, IncidentPage, IncidentPriority, IncidentStatus, MyIncident } from "../types";

const multipart = { headers: { "Content-Type": "multipart/form-data" } };

/** Administradora: bandeja por prioridad. Cada función es un endpoint del backend. */
export const incidentService = {
  list: (complexId: string, p: { status?: IncidentStatus; page: number; pageSize: number }) =>
    apiClient.get<IncidentPage>(`/complexes/${complexId}/incidents`, { params: p }).then((r) => r.data),
  one: (complexId: string, id: string) => apiClient.get<IncidentDetail>(`/complexes/${complexId}/incidents/${id}`).then((r) => r.data),
  setStatus: (complexId: string, id: string, status: IncidentStatus, note?: string) =>
    apiClient.post<IncidentDetail>(`/complexes/${complexId}/incidents/${id}/status`, { status, note }).then((r) => r.data),
  /** Deshace el último cambio de estado, en el primer minuto. */
  undo: (complexId: string, id: string) => apiClient.post<IncidentDetail>(`/complexes/${complexId}/incidents/${id}/undo`).then((r) => r.data),
  setPriority: (complexId: string, id: string, priority: IncidentPriority, category?: IncidentCategory) =>
    apiClient.put<IncidentDetail>(`/complexes/${complexId}/incidents/${id}/priority`, { priority, category }).then((r) => r.data),
  addNote: (complexId: string, id: string, note: string) =>
    apiClient.post<IncidentDetail>(`/complexes/${complexId}/incidents/${id}/notes`, { note }).then((r) => r.data),
  /** Descarga con la sesión y devuelve una URL temporal para abrir la foto. */
  photo: (complexId: string, id: string) =>
    apiClient.get<Blob>(`/complexes/${complexId}/incidents/${id}/photo`, { responseType: "blob" }).then((r) => URL.createObjectURL(r.data)),
};

/** Residente: reporta y sigue lo suyo. Multipart: location, description y photo opcional. */
export const myIncidentService = {
  list: () => apiClient.get<MyIncident[]>("/me/incidents").then((r) => r.data),
  report: (form: FormData) => apiClient.post<MyIncident>("/me/incidents", form, multipart).then((r) => r.data),
};

/** Portería reporta durante su turno. */
export const gateIncidentService = {
  report: (form: FormData) => apiClient.post<MyIncident>("/gate/incidents", form, multipart).then((r) => r.data),
};
