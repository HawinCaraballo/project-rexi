import { USE_DEMO_DATA } from "@/lib/constants";
import { apiClient } from "@/services/api";
import type { NewStaff, StaffAccess, StaffSecret, StaffUser } from "../types";
import { staffDemo } from "./staffDemo";

const base = (complexId: string) => `/complexes/${complexId}/users`;

const api = {
  list: (complexId: string) => apiClient.get<StaffUser[]>(base(complexId)).then((r) => r.data),
  create: (complexId: string, body: NewStaff) => apiClient.post<StaffAccess>(base(complexId), body).then((r) => r.data),
  /** Datos temporales nuevos: los de hoy dejan de servir y se cierran sus sesiones. */
  reset: (complexId: string, id: string, secret: StaffSecret) => apiClient.post<StaffAccess>(`${base(complexId)}/${id}/reset-${secret}`).then((r) => r.data),
  setActive: (complexId: string, id: string, active: boolean) =>
    apiClient.post<StaffUser>(`${base(complexId)}/${id}/${active ? "activate" : "deactivate"}`).then((r) => r.data),
};

export type StaffService = typeof api;

export const staffService: StaffService = USE_DEMO_DATA ? staffDemo : api;
