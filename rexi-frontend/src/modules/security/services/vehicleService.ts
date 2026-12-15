import { apiClient } from "@/services/api";
import type { MyVehicles, RegisterVehicleInput, Vehicle } from "../types";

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
  withdraw: (id: string) => apiClient.delete(`/me/vehicles/${id}`).then(() => undefined),
  deactivate: (id: string) => apiClient.post<Vehicle>(`/me/vehicles/${id}/deactivate`).then((r) => r.data),
};
