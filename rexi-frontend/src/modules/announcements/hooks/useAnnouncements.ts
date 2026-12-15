import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { announcementService } from "../services/announcementService";
import type { AnnouncementInput, Audience } from "../types";

const clave = ["announcements"] as const;

export function useAnnouncements(complexId: string | null) {
  return useQuery({
    queryKey: [...clave, "admin", complexId],
    queryFn: () => announcementService.list(complexId!),
    enabled: Boolean(complexId),
  });
}

export function useAnnouncement(complexId: string | null, id: string | null) {
  return useQuery({
    queryKey: [...clave, "admin", complexId, id],
    queryFn: () => announcementService.get(complexId!, id!),
    enabled: Boolean(complexId && id),
  });
}

/** Alcance de la audiencia mientras la administradora la arma. */
export function useReach(complexId: string | null, audience: Audience | null) {
  return useQuery({
    queryKey: [...clave, "reach", complexId, audience],
    queryFn: () => announcementService.reach(complexId!, audience!),
    enabled: Boolean(complexId && audience),
    placeholderData: (prev) => prev,
  });
}

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useSaveAnnouncement(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: ({
      id,
      input,
    }: {
      id: string | null;
      input: AnnouncementInput;
    }) =>
      id
        ? announcementService.update(complexId!, id, input)
        : announcementService.create(complexId!, input),
    onSuccess: refresh,
  });
}

export function useWithdrawAnnouncement(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: ({ id, scheduled }: { id: string; scheduled: boolean }) =>
      scheduled
        ? announcementService.cancelSchedule(complexId!, id)
        : announcementService.withdraw(complexId!, id),
    onSuccess: refresh,
  });
}

export function useMyAnnouncements(enabled: boolean) {
  return useQuery({
    queryKey: [...clave, "mine"],
    queryFn: announcementService.mine,
    enabled,
  });
}

/** Abrir el detalle lo marca leído: al volver, la lista ya no lo muestra sin leer. */
export function useMyAnnouncement(id: string | null) {
  const qc = useQueryClient();
  return useQuery({
    queryKey: [...clave, "mine", id],
    queryFn: async () => {
      const a = await announcementService.mineOne(id!);
      void qc.invalidateQueries({ queryKey: [...clave, "mine"], exact: true });
      return a;
    },
    enabled: Boolean(id),
    retry: false,
  });
}
