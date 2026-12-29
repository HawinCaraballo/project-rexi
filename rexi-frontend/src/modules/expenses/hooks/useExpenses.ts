import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { expenseService } from "../services/expenseService";
import type { ExpenseStatus, ReserveSetting } from "../types";

const clave = ["expenses"] as const;

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useExpenses(
  complexId: string | null,
  filtro: { month?: string; categoryId?: string; status?: ExpenseStatus },
  page: number,
  pageSize = 20,
) {
  return useQuery({
    queryKey: [...clave, "list", complexId, filtro, page, pageSize],
    queryFn: () => expenseService.list(complexId!, { ...filtro, page, pageSize }),
    enabled: Boolean(complexId),
    placeholderData: keepPreviousData,
  });
}

export function useExpense(complexId: string | null, id: string | null) {
  return useQuery({ queryKey: [...clave, "one", complexId, id], queryFn: () => expenseService.get(complexId!, id!), enabled: Boolean(complexId && id) });
}

export function useSaveExpense(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id?: string; form: FormData }) => (v.id ? expenseService.update(complexId!, v.id, v.form) : expenseService.create(complexId!, v.form)),
    onSuccess: refresh,
  });
}

export function useVoidExpense(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (v: { id: string; reason: string }) => expenseService.void(complexId!, v.id, v.reason), onSuccess: refresh });
}

/** Deshace la anulación. */
export function useUndoVoidExpense(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (id: string) => expenseService.undoVoid(complexId!, id), onSuccess: refresh });
}

export function useExpenseCategories(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "categories", complexId], queryFn: () => expenseService.categories(complexId!), enabled: Boolean(complexId) });
}

export function useCreateCategory(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (name: string) => expenseService.createCategory(complexId!, name), onSuccess: refresh });
}

export function useBudget(complexId: string | null, year: number) {
  return useQuery({ queryKey: [...clave, "budget", complexId, year], queryFn: () => expenseService.budget(complexId!, year), enabled: Boolean(complexId) });
}

export function useSaveBudget(complexId: string | null, year: number) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (lines: { categoryId: string; amount: number }[]) => expenseService.saveBudget(complexId!, year, lines),
    onSuccess: refresh,
  });
}

export function useReserveFund(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "reserve", complexId], queryFn: () => expenseService.reserve(complexId!), enabled: Boolean(complexId) });
}

export function useSaveReserveFund(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { kind: ReserveSetting["kind"] | "none"; value?: number }) => expenseService.saveReserve(complexId!, v.kind, v.value),
    onSuccess: refresh,
  });
}

export function useExpenseReport(complexId: string | null, from: string, to: string, enabled = true) {
  return useQuery({ queryKey: [...clave, "report", complexId, from, to], queryFn: () => expenseService.report(complexId!, from, to), enabled: Boolean(complexId) && enabled });
}
