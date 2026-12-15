import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { visitService } from "../services/visitService";
import type { VisitGroup } from "../types";

const clave = ["visits"] as const;

export function useMyVisits(enabled: boolean, group?: VisitGroup) {
  return useQuery({ queryKey: [...clave, "list", group ?? "all"], queryFn: () => visitService.list(group), enabled });
}

export function useVisitorRules(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "rules"], queryFn: visitService.rules, enabled });
}

export function useVisit(enabled: boolean, id: string) {
  return useQuery({ queryKey: [...clave, "detail", id], queryFn: () => visitService.get(id), enabled, retry: (n, e) => (e as { status?: number }).status !== 404 && n < 2 });
}

export function useCreateVisit() {
  const qc = useQueryClient();
  return useMutation({ mutationFn: visitService.create, onSuccess: () => qc.invalidateQueries({ queryKey: clave }) });
}

/** Cancelar o extender: el detalle queda con la respuesta y la lista se vuelve a pedir. */
export function useChangeVisit(id: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (c: { cancel: true } | { endsAt: string }) => ("cancel" in c ? visitService.cancel(id) : visitService.extend(id, c.endsAt)),
    onSuccess: (v) => {
      qc.setQueryData([...clave, "detail", id], v);
      void qc.invalidateQueries({ queryKey: [...clave, "list"] });
    },
  });
}
