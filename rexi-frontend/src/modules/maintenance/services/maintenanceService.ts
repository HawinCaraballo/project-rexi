import { apiClient } from "@/services/api";
import type { AreaCount, MyTicket, PreventiveTask, Provider, TaskInput, TicketDetail, TicketPage, TicketStatus } from "../types";

const multipart = { headers: { "Content-Type": "multipart/form-data" } };

/** Administradora: bandeja, proveedores y preventivo. Cada función es un endpoint del backend. */
export const maintenanceService = {
  tickets: (complexId: string, p: { status?: TicketStatus; area?: string; page: number; pageSize: number }) =>
    apiClient.get<TicketPage>(`/complexes/${complexId}/maintenance/tickets`, { params: p }).then((r) => r.data),
  areas: (complexId: string) => apiClient.get<AreaCount[]>(`/complexes/${complexId}/maintenance/areas`).then((r) => r.data),
  ticket: (complexId: string, id: string) => apiClient.get<TicketDetail>(`/complexes/${complexId}/maintenance/tickets/${id}`).then((r) => r.data),
  /** Multipart: area, description y photo opcional (JPG, PNG, HEIC o WEBP, 10 MB). */
  create: (complexId: string, form: FormData) =>
    apiClient.post<TicketDetail>(`/complexes/${complexId}/maintenance/tickets`, form, multipart).then((r) => r.data),
  assign: (complexId: string, id: string, providerId: string, note?: string) =>
    apiClient.post<TicketDetail>(`/complexes/${complexId}/maintenance/tickets/${id}/assign`, { providerId, note }).then((r) => r.data),
  setStatus: (complexId: string, id: string, status: TicketStatus, note?: string) =>
    apiClient.post<TicketDetail>(`/complexes/${complexId}/maintenance/tickets/${id}/status`, { status, note }).then((r) => r.data),
  /** Deshace el último cambio de estado, en el primer minuto. */
  undo: (complexId: string, id: string) => apiClient.post<TicketDetail>(`/complexes/${complexId}/maintenance/tickets/${id}/undo`).then((r) => r.data),
  addNote: (complexId: string, id: string, note: string) =>
    apiClient.post<TicketDetail>(`/complexes/${complexId}/maintenance/tickets/${id}/notes`, { note }).then((r) => r.data),
  /** Descarga con la sesión y devuelve una URL temporal para abrir la foto. */
  photo: (complexId: string, id: string) =>
    apiClient.get<Blob>(`/complexes/${complexId}/maintenance/tickets/${id}/photo`, { responseType: "blob" }).then((r) => URL.createObjectURL(r.data)),

  providers: (complexId: string) => apiClient.get<Provider[]>(`/complexes/${complexId}/maintenance/providers`).then((r) => r.data),
  saveProvider: (complexId: string, body: { name: string; specialty: string; contact: string }, id?: string) =>
    (id
      ? apiClient.put<Provider>(`/complexes/${complexId}/maintenance/providers/${id}`, body)
      : apiClient.post<Provider>(`/complexes/${complexId}/maintenance/providers`, body)
    ).then((r) => r.data),
  setProviderActive: (complexId: string, id: string, active: boolean) =>
    apiClient.post<Provider>(`/complexes/${complexId}/maintenance/providers/${id}/${active ? "activate" : "deactivate"}`).then((r) => r.data),

  tasks: (complexId: string) => apiClient.get<PreventiveTask[]>(`/complexes/${complexId}/maintenance/preventive`).then((r) => r.data),
  saveTask: (complexId: string, body: TaskInput, id?: string) =>
    (id
      ? apiClient.put<PreventiveTask>(`/complexes/${complexId}/maintenance/preventive/${id}`, body)
      : apiClient.post<PreventiveTask>(`/complexes/${complexId}/maintenance/preventive`, body)
    ).then((r) => r.data),
  changeTask: (complexId: string, id: string, action: "pause" | "resume" | "retire") =>
    apiClient.post<PreventiveTask>(`/complexes/${complexId}/maintenance/preventive/${id}/${action}`).then((r) => r.data),
};

/** Residente: solo lo que pidió. */
export const myMaintenanceService = {
  list: () => apiClient.get<MyTicket[]>("/me/maintenance").then((r) => r.data),
  create: (form: FormData) => apiClient.post<MyTicket>("/me/maintenance", form, multipart).then((r) => r.data),
  confirm: (id: string) => apiClient.post<MyTicket>(`/me/maintenance/${id}/confirm`).then((r) => r.data),
  reopen: (id: string) => apiClient.post<MyTicket>(`/me/maintenance/${id}/reopen`).then((r) => r.data),
  photo: (id: string) => apiClient.get<Blob>(`/me/maintenance/${id}/photo`, { responseType: "blob" }).then((r) => URL.createObjectURL(r.data)),
};
