import { apiClient } from "@/services/api";
import type {
  AdminZones,
  Booking,
  Closure,
  MyBookingZones,
  NewBooking,
  NewClosure,
  Zone,
  ZoneAvailability,
  ZoneInput,
} from "../types";

/** C5 Reservas (residente) y A6 Zonas comunes (administradora). */
export const bookingService = {
  mine: () => apiClient.get<Booking[]>("/me/bookings").then((r) => r.data),
  zones: () =>
    apiClient.get<MyBookingZones>("/me/bookings/zones").then((r) => r.data),
  availability: (zoneId: string) =>
    apiClient
      .get<ZoneAvailability>(`/me/bookings/zones/${zoneId}/availability`)
      .then((r) => r.data),
  create: (body: NewBooking) =>
    apiClient.post<Booking>("/me/bookings", body).then((r) => r.data),
  cancel: (id: string) =>
    apiClient.post(`/me/bookings/${id}/cancel`).then(() => undefined),

  adminZones: (complexId: string) =>
    apiClient
      .get<AdminZones>(`/complexes/${complexId}/booking-zones`)
      .then((r) => r.data),
  adminZone: (complexId: string, id: string) =>
    apiClient
      .get<Zone>(`/complexes/${complexId}/booking-zones/${id}`)
      .then((r) => r.data),
  saveZone: (complexId: string, id: string | null, body: ZoneInput) =>
    (id
      ? apiClient.put<Zone>(`/complexes/${complexId}/booking-zones/${id}`, body)
      : apiClient.post<Zone>(`/complexes/${complexId}/booking-zones`, body)
    ).then((r) => r.data),
  close: (complexId: string, zoneId: string, body: NewClosure) =>
    apiClient
      .post<{ closure: Closure; cancelled: number }>(
        `/complexes/${complexId}/booking-zones/${zoneId}/closures`,
        body,
      )
      .then((r) => r.data),
  removeClosure: (complexId: string, id: string) =>
    apiClient
      .delete(`/complexes/${complexId}/booking-zones/closures/${id}`)
      .then(() => undefined),
  restoreClosure: (complexId: string, id: string) =>
    apiClient
      .post(`/complexes/${complexId}/booking-zones/closures/${id}/restore`)
      .then(() => undefined),
};
