import { apiClient } from "@/services/api";
import type {
  DeliverParcels,
  MyParcels,
  Parcel,
  ParcelDelivery,
  ParcelUnit,
  ParcelView,
} from "../types";

/** B3 Encomiendas (portería) y la tarjeta de C1 Inicio (residente). */
export const parcelService = {
  list: (view: ParcelView) =>
    apiClient
      .get<Parcel[]>("/gate/parcels", { params: { view } })
      .then((r) => r.data),
  /** Multipart: unitId o recipient, kind, sender y photo opcionales. */
  register: (form: FormData) =>
    apiClient
      .post<Parcel>("/gate/parcels", form, {
        headers: { "Content-Type": "multipart/form-data" },
      })
      .then((r) => r.data),
  assign: (id: string, unitId: string) =>
    apiClient
      .put<Parcel>(`/gate/parcels/${id}/unit`, { unitId })
      .then((r) => r.data),
  unit: (unitId: string) =>
    apiClient
      .get<ParcelUnit>(`/gate/parcels/units/${unitId}`)
      .then((r) => r.data),
  deliver: (body: DeliverParcels) =>
    apiClient
      .post<ParcelDelivery>("/gate/parcels/deliveries", body)
      .then((r) => r.data),
  undo: (deliveryId: string) =>
    apiClient
      .post(`/gate/parcels/deliveries/${deliveryId}/undo`)
      .then(() => undefined),
  mine: (unitId?: string | null) =>
    apiClient
      .get<MyParcels>("/me/parcels", {
        params: unitId ? { unitId } : undefined,
      })
      .then((r) => r.data),
};
