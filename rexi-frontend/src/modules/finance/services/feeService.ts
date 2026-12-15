import { apiClient } from "@/services/api";
import type { Account, Fee, FeePreview, FeeRequirements, GenerateFeesInput, GenerateFeesResult, ReceiptDispatch } from "../types";

/** A5 Generar cuotas (CU-1.02.01 a .04). Endpoints de rexi-backend › FeesController. */
export const feeService = {
  requirements: (complexId: string) => apiClient.get<FeeRequirements>(`/complexes/${complexId}/fees/requirements`).then((r) => r.data),
  preview: (complexId: string, period: string, dueDate?: string) =>
    apiClient.get<FeePreview>(`/complexes/${complexId}/fees/preview`, { params: { period, dueDate: dueDate || undefined } }).then((r) => r.data),
  list: (complexId: string, period: string) => apiClient.get<Fee[]>(`/complexes/${complexId}/fees`, { params: { period } }).then((r) => r.data),
  generate: (complexId: string, body: GenerateFeesInput) =>
    apiClient.post<GenerateFeesResult>(`/complexes/${complexId}/fees/generate`, { ...body, dueDate: body.dueDate || undefined }).then((r) => r.data),
  voidDraft: (complexId: string, period: string) =>
    apiClient.post<{ voided: number }>(`/complexes/${complexId}/fees/${period}/void-draft`).then((r) => r.data.voided),
  /** CU-1.02.05: arranca el envío en segundo plano (idempotente) y devuelve el avance. */
  send: (complexId: string, period: string) => apiClient.post<ReceiptDispatch>(`/complexes/${complexId}/fees/${period}/send`).then((r) => r.data),
  dispatch: (complexId: string, period: string) => apiClient.get<ReceiptDispatch>(`/complexes/${complexId}/fees/${period}/dispatch`).then((r) => r.data),
  cancelDispatch: (complexId: string, period: string) =>
    apiClient.post<ReceiptDispatch>(`/complexes/${complexId}/fees/${period}/dispatch/cancel`).then((r) => r.data),
};

/** Mi cuenta del residente (CU-1.02.06). Endpoint de rexi-backend › AccountController. */
export const accountService = {
  mine: () => apiClient.get<Account>("/me/account").then((r) => r.data),
};
