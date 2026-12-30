import { apiClient } from "@/services/api";
import type { GateReview, OfflineEvent, OfflineList } from "../types";

/** Portería sin conexión (E09 › CU-1.09.11 y .12). */
export const offlineService = {
  list: () => apiClient.get<OfflineList>("/gate/offline-list", { timeout: 10_000 }).then((r) => r.data),
  /** Máximo 100 por envío. `sentAt` corrige un reloj del equipo adelantado o atrasado. */
  sync: (events: OfflineEvent[]) =>
    apiClient.post<{ localIds: string[]; review: number }>("/gate/offline-events", { sentAt: new Date().toISOString(), events }, { timeout: 30_000 }).then((r) => r.data),
  reviews: (complexId: string) => apiClient.get<GateReview[]>(`/complexes/${complexId}/gate-reviews`).then((r) => r.data),
  markReviewed: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/gate-reviews/${id}/reviewed`).then(() => undefined),
};
