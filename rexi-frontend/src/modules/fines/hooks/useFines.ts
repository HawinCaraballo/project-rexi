import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { complexFineService, gateFineService, myFineService } from "../services/fineService";
import type { FineStatus } from "../types";

const clave = ["fines"] as const;

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useGateFines(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "gate"], queryFn: gateFineService.list, enabled });
}

export function useProposeFine() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: gateFineService.propose, onSuccess: refresh });
}

export function useComplexFines(complexId: string | null, status: FineStatus | undefined, towerId: string | undefined, page: number, pageSize = 20) {
  return useQuery({
    queryKey: [...clave, "admin", complexId, status, towerId, page, pageSize],
    queryFn: () => complexFineService.list(complexId!, { status, towerId, page, pageSize }),
    enabled: Boolean(complexId),
    placeholderData: keepPreviousData,
  });
}

export function useFineAppeals(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "appeals", complexId], queryFn: () => complexFineService.appeals(complexId!), enabled: Boolean(complexId) });
}

export function useFine(complexId: string | null, id: string | null) {
  return useQuery({ queryKey: [...clave, "admin-one", complexId, id], queryFn: () => complexFineService.get(complexId!, id!), enabled: Boolean(complexId && id) });
}

export function useDecideFine(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id: string; action: "approve" | "reject" | "annul" | "accept" | "dismiss"; amount?: number; reason?: string }) => {
      const c = complexId!;
      if (v.action === "approve") return complexFineService.approve(c, v.id, v.amount!);
      if (v.action === "reject") return complexFineService.reject(c, v.id, v.reason ?? "");
      if (v.action === "annul") return complexFineService.annul(c, v.id, v.reason ?? "");
      return complexFineService.resolveAppeal(c, v.id, v.action === "accept", v.reason ?? "");
    },
    onSuccess: refresh,
  });
}

/** Deshace la última decisión sobre la multa. */
export function useUndoFine(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (id: string) => complexFineService.undo(complexId!, id), onSuccess: refresh });
}

export function useMyFines(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "mine"], queryFn: myFineService.list, enabled });
}

export function useMyFine(id: string | null) {
  return useQuery({ queryKey: [...clave, "mine", id], queryFn: () => myFineService.get(id!), enabled: Boolean(id) });
}

export function useAppealFine() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (v: { id: string; form: FormData }) => myFineService.appeal(v.id, v.form), onSuccess: refresh });
}
