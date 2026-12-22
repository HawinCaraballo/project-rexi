import { apiClient } from "@/services/api";
import type { Canales, NotificacionesPage, Preferencia } from "../types";

/** Bandeja de quien tiene la sesión. Cada función es un endpoint del backend (centro-notificaciones). */
export const notificationService = {
  list: (page: number, pageSize: number) =>
    apiClient.get<NotificacionesPage>("/me/notifications", { params: { page, pageSize } }).then((r) => r.data),
  unread: () => apiClient.get<number>("/me/notifications/unread-count").then((r) => r.data),
  read: (id: string) => apiClient.post(`/me/notifications/${id}/read`).then(() => undefined),
  readAll: () => apiClient.post("/me/notifications/read-all").then(() => undefined),
  preferences: () => apiClient.get<Preferencia[]>("/me/notification-preferences").then((r) => r.data),
  /** Correo y push, si tienen proveedor. */
  channels: () => apiClient.get<Canales>("/me/notification-channels").then((r) => r.data),
  /** Guarda los canales por tipo; la app de un aviso crítico queda activa aunque llegue apagada. */
  savePreferences: (rows: { type: string; inApp: boolean; email: boolean; push: boolean }[]) =>
    apiClient.put<Preferencia[]>("/me/notification-preferences", { rows }).then((r) => r.data),
};
