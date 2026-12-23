"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { isApiError } from "@/lib/apiErrors";
import { accountService, extraordinaryService, feeService, receiptService, unitAccountService } from "../services/feeService";
import type { ExtraordinaryFeeInput, ExtraordinarySplit, GenerateFeesInput, RegisterPaymentInput } from "../types";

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

/** Abre la página del proveedor. Si resulta que ya no debe nada (409), refresca la cuenta. */
export function useStartOnlinePayment() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: accountService.startOnlinePayment,
    onError: (e) => (isApiError(e) && e.status === 409 ? qc.invalidateQueries({ queryKey: ["me", "account"] }) : undefined),
  });
}

/** Resultado de un pago en línea. Mientras esté pendiente se consulta cada 3 s el primer minuto y luego cada 15 s. */
export function useOnlinePayment(reference: string | null) {
  return useQuery({
    queryKey: ["me", "online-payments", reference],
    queryFn: () => accountService.onlinePayment(reference!),
    enabled: Boolean(reference),
    refetchInterval: (q) => (q.state.data?.status === "pending" ? (q.state.dataUpdateCount < 20 ? 3_000 : 15_000) : false),
  });
}

const receiptKeys = { list: (complexId: string) => ["receipts", complexId] as const };

export function useValidatingReceipts(complexId: string | null) {
  return useQuery({ queryKey: receiptKeys.list(complexId ?? ""), queryFn: () => receiptService.list(complexId!), enabled: Boolean(complexId) });
}

export function useReceiptFile(complexId: string | null, id: string | null) {
  return useQuery({
    queryKey: ["receipts", complexId, id, "file"],
    queryFn: () => receiptService.file(complexId!, id!),
    enabled: Boolean(complexId && id),
    staleTime: Infinity,
    retry: false,
  });
}

export type ReceiptAction = { id: string } & ({ kind: "validate" } | { kind: "hold" } | { kind: "undo" } | { kind: "reject"; reason: string });

/** Validar, rechazar, dejar en espera o deshacer; al terminar, vuelve a leer la lista. */
export function useReviewReceipt(complexId: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (a: ReceiptAction) =>
      a.kind === "reject" ? receiptService.reject(complexId!, a.id, a.reason) : receiptService[a.kind](complexId!, a.id),
    onSettled: () => qc.invalidateQueries({ queryKey: receiptKeys.list(complexId ?? "") }),
  });
}

export function useAccountUnits(complexId: string | null) {
  return useQuery({ queryKey: ["accounts", complexId], queryFn: () => unitAccountService.units(complexId!), enabled: Boolean(complexId) });
}

export function useUnitAccount(complexId: string | null, unitId: string | null) {
  return useQuery({
    queryKey: ["accounts", complexId, unitId],
    queryFn: () => unitAccountService.get(complexId!, unitId!),
    enabled: Boolean(complexId && unitId),
  });
}

export function useRegisterPayment(complexId: string | null, unitId: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: RegisterPaymentInput) => unitAccountService.register(complexId!, unitId!, body),
    onSuccess: (r) => qc.setQueryData(["accounts", complexId, unitId], r.account),
  });
}

export function useVoidPayment(complexId: string | null, unitId: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ paymentId, reason }: { paymentId: string; reason: string }) => unitAccountService.void(complexId!, unitId!, paymentId, reason),
    onSuccess: (r) => qc.setQueryData(["accounts", complexId, unitId], r.account),
  });
}

const extraKeys = {
  all: (complexId: string) => ["complexes", complexId, "extraordinary-fees"] as const,
  preview: (complexId: string, split: ExtraordinarySplit, amount: number) => ["complexes", complexId, "extraordinary-fees", "preview", split, amount] as const,
};

export function useExtraordinaryFees(complexId: string | null) {
  return useQuery({ queryKey: extraKeys.all(complexId ?? ""), queryFn: () => extraordinaryService.list(complexId!), enabled: Boolean(complexId) });
}

/** Reparto por unidad antes de guardar: se pide solo al abrirlo. Sin caché, porque los coeficientes pueden cambiar. */
export function useExtraordinaryPreview(complexId: string, split: ExtraordinarySplit, amount: number, enabled: boolean) {
  return useQuery({
    queryKey: extraKeys.preview(complexId, split, amount),
    queryFn: () => extraordinaryService.preview(complexId, split, amount),
    enabled: enabled && Boolean(complexId),
    gcTime: 0,
    retry: false,
  });
}

/** Crear, editar y cancelar cambian lo que muestra la vista previa de cuotas: se refrescan las dos listas. */
function useInvalidateExtraordinary(complexId: string) {
  const qc = useQueryClient();
  return () => Promise.all([qc.invalidateQueries({ queryKey: extraKeys.all(complexId) }), qc.invalidateQueries({ queryKey: feeKeys.all(complexId) })]);
}

export function useSaveExtraordinaryFee(complexId: string) {
  const invalidate = useInvalidateExtraordinary(complexId);
  return useMutation({
    mutationFn: ({ id, body }: { id: string | null; body: ExtraordinaryFeeInput }) =>
      id ? extraordinaryService.update(complexId, id, body) : extraordinaryService.create(complexId, body),
    onSuccess: () => invalidate(),
  });
}

export function useCancelExtraordinaryFee(complexId: string) {
  const invalidate = useInvalidateExtraordinary(complexId);
  return useMutation({
    mutationFn: ({ id, reason }: { id: string; reason?: string }) => extraordinaryService.cancel(complexId, id, reason),
    onSuccess: () => invalidate(),
  });
}
