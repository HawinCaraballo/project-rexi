import { apiClient } from "@/services/api";
import type { Budget, Expense, ExpenseCategory, ExpenseDetail, ExpenseList, ExpenseReport, ExpenseStatus, ReserveSetting } from "../types";

const multipart = { headers: { "Content-Type": "multipart/form-data" } };

/** Administradora: gastos, categorías, presupuesto, fondo de reserva y reporte. Cada función es un endpoint del backend. */
export const expenseService = {
  list: (complexId: string, p: { month?: string; categoryId?: string; status?: ExpenseStatus; page: number; pageSize: number }) =>
    apiClient.get<ExpenseList>(`/complexes/${complexId}/expenses`, { params: p }).then((r) => r.data),
  get: (complexId: string, id: string) => apiClient.get<ExpenseDetail>(`/complexes/${complexId}/expenses/${id}`).then((r) => r.data),
  /** Multipart: categoryId, description, supplier, date, amount y support opcional (PDF, JPG o PNG, 10 MB). */
  create: (complexId: string, form: FormData) =>
    apiClient.post<ExpenseDetail>(`/complexes/${complexId}/expenses`, form, multipart).then((r) => r.data),
  update: (complexId: string, id: string, form: FormData) =>
    apiClient.put<ExpenseDetail>(`/complexes/${complexId}/expenses/${id}`, form, multipart).then((r) => r.data),
  void: (complexId: string, id: string, reason: string) =>
    apiClient.post(`/complexes/${complexId}/expenses/${id}/void`, { reason }).then(() => undefined),
  /** Deshace la anulación, en el primer minuto. */
  undoVoid: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/expenses/${id}/undo`).then(() => undefined),
  /** Descarga con la sesión y devuelve una URL temporal para abrir el soporte. */
  support: (complexId: string, id: string) =>
    apiClient.get<Blob>(`/complexes/${complexId}/expenses/${id}/support`, { responseType: "blob" }).then((r) => URL.createObjectURL(r.data)),

  categories: (complexId: string) => apiClient.get<ExpenseCategory[]>(`/complexes/${complexId}/expense-categories`).then((r) => r.data),
  createCategory: (complexId: string, name: string) =>
    apiClient.post<ExpenseCategory>(`/complexes/${complexId}/expense-categories`, { name }).then((r) => r.data),

  budget: (complexId: string, year: number) => apiClient.get<Budget>(`/complexes/${complexId}/budget`, { params: { year } }).then((r) => r.data),
  saveBudget: (complexId: string, year: number, lines: { categoryId: string; amount: number }[]) =>
    apiClient.put<Budget>(`/complexes/${complexId}/budget/${year}`, { lines }).then((r) => r.data),

  reserve: (complexId: string) =>
    apiClient.get<ReserveSetting | "">(`/complexes/${complexId}/budget/reserve-fund`).then((r) => (r.data === "" || !r.data ? null : r.data)),
  saveReserve: (complexId: string, kind: ReserveSetting["kind"] | "none", value?: number) =>
    apiClient.put<ReserveSetting | "">(`/complexes/${complexId}/budget/reserve-fund`, { kind, value }).then((r) => (r.data === "" || !r.data ? null : r.data)),

  report: (complexId: string, from: string, to: string) =>
    apiClient.get<ExpenseReport>(`/complexes/${complexId}/reports/expenses`, { params: { from, to } }).then((r) => r.data),
};

export type { Expense };
