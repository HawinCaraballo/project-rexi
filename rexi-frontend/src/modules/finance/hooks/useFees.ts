"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { accountService, feeService } from "../services/feeService";
import type { GenerateFeesInput } from "../types";

export const feeKeys = {
  all: (complexId: string) => ["complexes", complexId, "fees"] as const,
  requirements: (complexId: string) => ["complexes", complexId, "fees", "requirements"] as const,
  preview: (complexId: string, period: string, dueDate: string) => ["complexes", complexId, "fees", "preview", period, dueDate] as const,
  list: (complexId: string, period: string) => ["complexes", complexId, "fees", "list", period] as const,
  dispatch: (complexId: string, period: string) => ["complexes", complexId, "fees", "dispatch", period] as const,
};

export function useFeeRequirements(complexId: string | null) {
  return useQuery({ queryKey: feeKeys.requirements(complexId ?? ""), queryFn: () => feeService.requirements(complexId!), enabled: Boolean(complexId) });
}

/** Vista previa; un 409 (faltan requisitos) no se reintenta. */
export function useFeePreview(complexId: string | null, period: string, dueDate: string, enabled: boolean) {
  return useQuery({
    queryKey: feeKeys.preview(complexId ?? "", period, dueDate),
    queryFn: () => feeService.preview(complexId!, period, dueDate),
    enabled: Boolean(complexId) && enabled,
    retry: false,
  });
}

export function useFees(complexId: string | null, period: string, enabled: boolean) {
  return useQuery({ queryKey: feeKeys.list(complexId ?? "", period), queryFn: () => feeService.list(complexId!, period), enabled: Boolean(complexId) && enabled });
}

function useInvalidateFees(complexId: string) {
  const qc = useQueryClient();
  return () => qc.invalidateQueries({ queryKey: feeKeys.all(complexId) });
}

export function useGenerateFees(complexId: string) {
  const invalidate = useInvalidateFees(complexId);
  // Sin reintento automático: si no hubo respuesta, la pantalla manda a revisar antes de repetir.
  return useMutation({ mutationFn: (body: GenerateFeesInput) => feeService.generate(complexId, body), onSuccess: () => invalidate() });
}

export function useVoidFeeDraft(complexId: string) {
  const invalidate = useInvalidateFees(complexId);
  return useMutation({ mutationFn: (period: string) => feeService.voidDraft(complexId, period), onSuccess: () => invalidate() });
}

/** Avance del envío; mientras va, se consulta cada segundo. */
export function useReceiptDispatch(complexId: string | null, period: string, enabled: boolean) {
  return useQuery({
    queryKey: feeKeys.dispatch(complexId ?? "", period),
    queryFn: () => feeService.dispatch(complexId!, period),
    enabled: Boolean(complexId) && enabled,
    refetchInterval: (q) => (q.state.data?.status === "sending" ? 1000 : false),
  });
}

export function useSendReceipts(complexId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (period: string) => feeService.send(complexId, period),
    onSuccess: (d, period) => qc.setQueryData(feeKeys.dispatch(complexId, period), d),
  });
}

export function useCancelDispatch(complexId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (period: string) => feeService.cancelDispatch(complexId, period),
    onSuccess: (d, period) => {
      qc.setQueryData(feeKeys.dispatch(complexId, period), d);
      return qc.invalidateQueries({ queryKey: feeKeys.list(complexId, period) });
    },
  });
}

export function useMyAccount(enabled: boolean) {
  return useQuery({ queryKey: ["me", "account"], queryFn: accountService.mine, enabled });
}

export function useSubmitReceipt() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: accountService.submitReceipt,
    onSuccess: (account) => qc.setQueryData(["me", "account"], account),
  });
}
