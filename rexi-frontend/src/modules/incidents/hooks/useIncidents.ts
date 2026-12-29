import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { gateIncidentService, incidentService, myIncidentService } from "../services/incidentService";
import type { IncidentCategory, IncidentPriority, IncidentStatus } from "../types";

const clave = ["incidents"] as const;

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useIncidents(complexId: string | null, status: IncidentStatus | undefined, page: number, pageSize = 20) {
  return useQuery({
    queryKey: [...clave, "list", complexId, status, page, pageSize],
    queryFn: () => incidentService.list(complexId!, { status, page, pageSize }),
    enabled: Boolean(complexId),
    placeholderData: keepPreviousData,
  });
}

export function useIncident(complexId: string | null, id: string | null) {
  return useQuery({ queryKey: [...clave, "one", complexId, id], queryFn: () => incidentService.one(complexId!, id!), enabled: Boolean(complexId && id) });
}

type Accion =
  | { id: string; kind: "status"; status: IncidentStatus; note?: string }
  | { id: string; kind: "priority"; priority: IncidentPriority; category?: IncidentCategory }
  | { id: string; kind: "note"; note: string };

export function useIncidentAction(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: Accion) =>
      v.kind === "status"
        ? incidentService.setStatus(complexId!, v.id, v.status, v.note)
        : v.kind === "priority"
          ? incidentService.setPriority(complexId!, v.id, v.priority, v.category)
          : incidentService.addNote(complexId!, v.id, v.note),
    onSuccess: refresh,
  });
}

/** Deshace el último cambio de estado. */
export function useUndoIncident(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (id: string) => incidentService.undo(complexId!, id), onSuccess: refresh });
}

export function useMyIncidents(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "mine"], queryFn: myIncidentService.list, enabled });
}

export function useReportIncident(from: "resident" | "gate") {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (form: FormData) => (from === "gate" ? gateIncidentService.report(form) : myIncidentService.report(form)), onSuccess: refresh });
}
