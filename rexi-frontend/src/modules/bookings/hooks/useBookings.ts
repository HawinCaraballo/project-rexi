import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { bookingService } from "../services/bookingService";
import type { NewBooking, NewClosure, ZoneInput } from "../types";

const clave = ["bookings"] as const;

export function useMyBookings(enabled: boolean) {
  return useQuery({
    queryKey: [...clave, "mine"],
    queryFn: bookingService.mine,
    enabled,
  });
}

export function useMyBookingZones(enabled: boolean) {
  return useQuery({
    queryKey: [...clave, "zones"],
    queryFn: bookingService.zones,
    enabled,
  });
}

export function useZoneAvailability(zoneId: string | null) {
  return useQuery({
    queryKey: [...clave, "availability", zoneId],
    queryFn: () => bookingService.availability(zoneId!),
    enabled: Boolean(zoneId),
    staleTime: 0,
  });
}

export function useAdminZones(complexId: string | null) {
  return useQuery({
    queryKey: [...clave, "admin", complexId],
    queryFn: () => bookingService.adminZones(complexId!),
    enabled: Boolean(complexId),
  });
}

export function useAdminZone(complexId: string | null, id: string | null) {
  return useQuery({
    queryKey: [...clave, "admin", complexId, id],
    queryFn: () => bookingService.adminZone(complexId!, id!),
    enabled: Boolean(complexId && id),
  });
}

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useCreateBooking() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (body: NewBooking) => bookingService.create(body),
    onSettled: refresh,
  });
}

export function useCancelBooking() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: bookingService.cancel, onSettled: refresh });
}

export function useSaveZone(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: ({ id, body }: { id: string | null; body: ZoneInput }) =>
      bookingService.saveZone(complexId!, id, body),
    onSuccess: refresh,
  });
}

export function useCloseZone(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: ({ zoneId, body }: { zoneId: string; body: NewClosure }) =>
      bookingService.close(complexId!, zoneId, body),
    onSuccess: refresh,
  });
}

export function useRemoveClosure(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: ({ id, restore }: { id: string; restore: boolean }) =>
      restore
        ? bookingService.restoreClosure(complexId!, id)
        : bookingService.removeClosure(complexId!, id),
    onSettled: refresh,
  });
}

export function usePendingBookings(complexId: string | null) {
  return useQuery({
    queryKey: [...clave, "admin", complexId, "pending"],
    queryFn: () => bookingService.pending(complexId!),
    enabled: Boolean(complexId),
  });
}

export function useBookingCalendar(
  complexId: string | null,
  month: string,
  zoneId: string | null,
) {
  return useQuery({
    queryKey: [...clave, "admin", complexId, "calendar", month, zoneId],
    queryFn: () => bookingService.calendar(complexId!, month, zoneId),
    enabled: Boolean(complexId),
  });
}

export type BookingDecision = { id: string } & (
  | { kind: "approve" }
  | { kind: "reject"; reason: string }
  | { kind: "cancel"; reason: string }
  | { kind: "undo" }
);

/** Aprobar, rechazar, cancelar o deshacer. No refresca sola: la pantalla refresca al terminar la salida de la fila. */
export function useDecideBooking(complexId: string | null) {
  return useMutation({
    mutationFn: (d: BookingDecision) =>
      d.kind === "approve"
        ? bookingService.approve(complexId!, d.id)
        : d.kind === "reject"
          ? bookingService.reject(complexId!, d.id, d.reason)
          : d.kind === "cancel"
            ? bookingService.cancelByAdmin(complexId!, d.id, d.reason)
            : bookingService.undo(complexId!, d.id),
  });
}

export const useRefreshBookings = useRefresh;
