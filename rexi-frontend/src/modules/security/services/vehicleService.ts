import { apiClient } from "@/services/api";
import type { PagedResult } from "@/types/api";
import type { AdminVehicle, AdminVehicleDetail, BatchApproveResult, MyVehicles, RegisterVehicleInput, UpdateVehicleInput, Vehicle, VehicleDecision, VehicleListParams } from "../types";

/** C3 Mis vehículos (CU-1.03.01, .02 y .05). Endpoints de rexi-backend › MyVehiclesController. */
export const myVehicleService = {
  list: () => apiClient.get<MyVehicles>("/me/vehicles").then((r) => r.data),
  register: ({ type, plate, brand, color, otherFormat, card }: RegisterVehicleInput) => {
    const form = new FormData();
    form.append("type", type);
    form.append("plate", plate);
    form.append("brand", brand);
    form.append("color", color);
    form.append("otherFormat", String(otherFormat));
    form.append("card", card);
    // Sin esto axios convertiría el FormData a JSON (el cliente manda JSON por defecto).
    return apiClient.post<Vehicle>("/me/vehicles", form, { headers: { "Content-Type": "multipart/form-data" } }).then((r) => r.data);
  },
  /** CU-1.03.03 y .04: corregir o editar. Sin tarjeta nueva se usa la que ya estaba. */
  update: (id: string, { type, plate, brand, color, otherFormat, card }: UpdateVehicleInput) => {
    const form = new FormData();
    form.append("type", type);
    form.append("plate", plate);
    form.append("brand", brand);
    form.append("color", color);
    form.append("otherFormat", String(otherFormat));
    if (card) form.append("card", card);
    return apiClient.put<Vehicle>(`/me/vehicles/${id}`, form, { headers: { "Content-Type": "multipart/form-data" } }).then((r) => r.data);
  },
  withdraw: (id: string) => apiClient.delete(`/me/vehicles/${id}`).then(() => undefined),
  deactivate: (id: string) => apiClient.post<Vehicle>(`/me/vehicles/${id}/deactivate`).then((r) => r.data),
};

/** A4 Vehículos de la administradora (CU-1.03.06 a .09). Endpoints de rexi-backend › ComplexVehiclesController. */
export const complexVehicleService = {
  list: (complexId: string, params: VehicleListParams) =>
    apiClient.get<PagedResult<AdminVehicle>>(`/complexes/${complexId}/vehicles`, { params }).then((r) => r.data),
  summary: (complexId: string) => apiClient.get<{ pending: number }>(`/complexes/${complexId}/vehicles/summary`).then((r) => r.data),
  get: (complexId: string, id: string) => apiClient.get<AdminVehicleDetail>(`/complexes/${complexId}/vehicles/${id}`).then((r) => r.data),
  /** La foto llega como blob porque la petición lleva el token. Solo la administradora. */
  card: (complexId: string, id: string) => apiClient.get<Blob>(`/complexes/${complexId}/vehicles/${id}/card`, { responseType: "blob" }).then((r) => r.data),
  decide: (complexId: string, id: string, decision: VehicleDecision, reason?: string) =>
    apiClient.post<AdminVehicleDetail>(`/complexes/${complexId}/vehicles/${id}/${decision}`, decision === "reject" ? { reason } : undefined).then((r) => r.data),
  approveBatch: (complexId: string, ids: string[]) =>
    apiClient.post<BatchApproveResult>(`/complexes/${complexId}/vehicles/approve-batch`, { ids }).then((r) => r.data),
};
