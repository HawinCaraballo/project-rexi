import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { maintenanceService, myMaintenanceService } from "../services/maintenanceService";
import type { TaskInput, TicketStatus } from "../types";

const clave = ["maintenance"] as const;

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useTickets(complexId: string | null, filtro: { status?: TicketStatus; area?: string }, page: number, pageSize = 20) {
  return useQuery({
    queryKey: [...clave, "list", complexId, filtro, page, pageSize],
    queryFn: () => maintenanceService.tickets(complexId!, { ...filtro, page, pageSize }),
    enabled: Boolean(complexId),
    placeholderData: keepPreviousData,
  });
}

export function useAreas(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "areas", complexId], queryFn: () => maintenanceService.areas(complexId!), enabled: Boolean(complexId) });
}

export function useTicket(complexId: string | null, id: string | null) {
  return useQuery({ queryKey: [...clave, "one", complexId, id], queryFn: () => maintenanceService.ticket(complexId!, id!), enabled: Boolean(complexId && id) });
}

export function useCreateTicket(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (form: FormData) => maintenanceService.create(complexId!, form), onSuccess: refresh });
}

export function useTicketAction(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id: string; kind: "assign" | "status" | "note"; providerId?: string; status?: TicketStatus; note?: string }) =>
      v.kind === "assign"
        ? maintenanceService.assign(complexId!, v.id, v.providerId!, v.note)
        : v.kind === "status"
          ? maintenanceService.setStatus(complexId!, v.id, v.status!, v.note)
          : maintenanceService.addNote(complexId!, v.id, v.note!),
    onSuccess: refresh,
  });
}

/** Deshace el último cambio de estado. */
export function useUndoTicket(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (id: string) => maintenanceService.undo(complexId!, id), onSuccess: refresh });
}

export function useProviders(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "providers", complexId], queryFn: () => maintenanceService.providers(complexId!), enabled: Boolean(complexId) });
}

export function useSaveProvider(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id?: string; name: string; specialty: string; contact: string }) =>
      maintenanceService.saveProvider(complexId!, { name: v.name, specialty: v.specialty, contact: v.contact }, v.id),
    onSuccess: refresh,
  });
}

export function useSetProviderActive(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (v: { id: string; active: boolean }) => maintenanceService.setProviderActive(complexId!, v.id, v.active), onSuccess: refresh });
}

export function usePreventiveTasks(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "tasks", complexId], queryFn: () => maintenanceService.tasks(complexId!), enabled: Boolean(complexId) });
}

export function useSaveTask(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (v: { id?: string; body: TaskInput }) => maintenanceService.saveTask(complexId!, v.body, v.id), onSuccess: refresh });
}

export function useChangeTask(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (v: { id: string; action: "pause" | "resume" | "retire" }) => maintenanceService.changeTask(complexId!, v.id, v.action), onSuccess: refresh });
}

export function useMyTickets(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "mine"], queryFn: myMaintenanceService.list, enabled });
}

export function useCreateMyTicket() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (form: FormData) => myMaintenanceService.create(form), onSuccess: refresh });
}

export function useAnswerMyTicket() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id: string; reopen: boolean }) => (v.reopen ? myMaintenanceService.reopen(v.id) : myMaintenanceService.confirm(v.id)),
    onSuccess: refresh,
  });
}
