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
