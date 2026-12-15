import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { pqrsService } from "../services/pqrsService";
import type { FilePqrsInput } from "../types";

const clave = ["pqrs"] as const;

export function usePqrsInbox(complexId: string | null) {
  return useQuery({
    queryKey: [...clave, "admin", complexId],
    queryFn: () => pqrsService.inbox(complexId!),
    enabled: Boolean(complexId),
  });
}

export function usePqrs(complexId: string | null, id: string | null) {
  return useQuery({
    queryKey: [...clave, "admin", complexId, id],
    queryFn: () => pqrsService.get(complexId!, id!),
    enabled: Boolean(complexId && id),
  });
}

export function useMyPqrsList(enabled: boolean) {
  return useQuery({
    queryKey: [...clave, "mine"],
    queryFn: pqrsService.mine,
    enabled,
  });
}

export function useMyPqrs(id: string | null) {
  return useQuery({
    queryKey: [...clave, "mine", id],
    queryFn: () => pqrsService.myOne(id!),
    enabled: Boolean(id),
  });
}

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useAnswerPqrs(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id: string; answer: boolean; text: string }) =>
      pqrsService.answer(complexId!, v.id, v.answer, v.text),
    onSuccess: refresh,
  });
}

export function useFilePqrs() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (input: FilePqrsInput) => pqrsService.file(input),
    onSuccess: refresh,
  });
}

/** Confirmar, deshacer la confirmación o reabrir (C5 Detalle). */
export function useMyPqrsAction() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (
      v:
        | { id: string; action: "confirm" | "undo" }
        | { id: string; action: "reopen"; text: string },
    ) =>
      v.action === "reopen"
        ? pqrsService.reopen(v.id, v.text)
        : v.action === "confirm"
          ? pqrsService.confirm(v.id)
          : pqrsService.undoConfirm(v.id),
    onSuccess: refresh,
  });
}
