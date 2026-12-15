import { apiClient } from "@/services/api";
import type { CreateVisitInput, Visit, VisitGroup, VisitorRules } from "../types";

/** C4 Mis visitantes (CU-1.04.01, .02 y .04 a .07). */
export const visitService = {
  list: (group?: VisitGroup) => apiClient.get<Visit[]>("/me/visits", { params: group ? { group } : undefined }).then((r) => r.data),
  rules: () => apiClient.get<VisitorRules>("/me/visits/rules").then((r) => r.data),
  get: (id: string) => apiClient.get<Visit>(`/me/visits/${id}`).then((r) => r.data),
  create: (input: CreateVisitInput) => apiClient.post<Visit>("/me/visits", input).then((r) => r.data),
  cancel: (id: string) => apiClient.post<Visit>(`/me/visits/${id}/cancel`).then((r) => r.data),
  extend: (id: string, endsAt: string) => apiClient.post<Visit>(`/me/visits/${id}/extend`, { endsAt }).then((r) => r.data),
};
