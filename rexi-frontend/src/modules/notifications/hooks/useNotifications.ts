import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";
import { notificationService } from "../services/notificationService";

const clave = ["notifications"] as const;

/** Contador de la campana: se refresca cada minuto; sin sesión o con datos de demostración no pregunta. */
export function useUnreadCount() {
  const { isAuthenticated } = useAuthStore();
  return useQuery({
    queryKey: [...clave, "unread"],
    queryFn: notificationService.unread,
    enabled: !USE_DEMO_DATA && isAuthenticated,
    refetchInterval: 60_000,
  });
}

export function useNotifications(enabled: boolean, page: number, pageSize = 20) {
  return useQuery({
    queryKey: [...clave, "list", page, pageSize],
    queryFn: () => notificationService.list(page, pageSize),
    enabled,
    placeholderData: keepPreviousData,
  });
}

export function useReadNotification() {
  const qc = useQueryClient();
  return useMutation({ mutationFn: notificationService.read, onSuccess: () => void qc.invalidateQueries({ queryKey: clave }) });
}

export function useReadAll() {
  const qc = useQueryClient();
  return useMutation({ mutationFn: notificationService.readAll, onSuccess: () => void qc.invalidateQueries({ queryKey: clave }) });
}

export function usePreferences(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "preferences"], queryFn: notificationService.preferences, enabled });
}

export function useChannels(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "channels"], queryFn: notificationService.channels, enabled });
}

export function useSavePreferences() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: notificationService.savePreferences,
    onSuccess: (rows) => qc.setQueryData([...clave, "preferences"], rows),
  });
}
