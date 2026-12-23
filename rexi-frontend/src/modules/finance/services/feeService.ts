import { apiClient } from "@/services/api";
import { guardarArchivo } from "@/lib/archivos";
import type { Account, OnlinePayment, VoidPaymentResult, RegisterPaymentInput, RegisterPaymentResult, SubmitReceiptInput, UnitAccount, UnitOption, ValidatingReceipt, Fee, FeePreview, FeeRequirements, GenerateFeesInput, GenerateFeesResult, ReceiptDispatch, ExtraordinaryFee, ExtraordinaryFeeInput, ExtraordinaryPreview, ExtraordinarySplit } from "../types";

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
  /** CU-1.02.07: comprobante en multipart; devuelve la cuenta con el pago en validación. */
  submitReceipt: ({ file, amount, paidOn, feeId }: SubmitReceiptInput) => {
    const form = new FormData();
    form.append("file", file);
    form.append("amount", String(amount));
    form.append("paidOn", paidOn);
    if (feeId) form.append("feeId", feeId);
    // Sin esto axios convertiría el FormData a JSON (el cliente manda JSON por defecto).
    return apiClient.post<Account>("/me/account/receipts", form, { headers: { "Content-Type": "multipart/form-data" } }).then((r) => r.data);
  },
  /** Pago en línea por el saldo completo; se sigue en `checkoutUrl`. */
  startOnlinePayment: (language: string) => apiClient.post<OnlinePayment>("/me/account/online-payments", { language }).then((r) => r.data),
  onlinePayment: (reference: string) => apiClient.get<OnlinePayment>(`/me/account/online-payments/${encodeURIComponent(reference)}`).then((r) => r.data),
  /** CU-1.02.06: PDF del recibo de una cuota, pagada o no. */
  feeReceipt: (feeId: string, period: string) =>
    apiClient.get<Blob>(`/me/account/fees/${feeId}/receipt`, { responseType: "blob" }).then((r) => guardarArchivo(r.data, `recibo-cuota-${period}.pdf`)),
  /** CU-1.02.11: paz y salvo del propietario con saldo 0. */
  clearance: () => apiClient.get<Blob>("/me/account/clearance", { responseType: "blob" }).then((r) => guardarArchivo(r.data, "paz-y-salvo.pdf")),
};

/** A5 Comprobantes por validar (CU-1.02.08). Endpoints de rexi-backend › ReceiptsController. */
export const receiptService = {
  list: (complexId: string) => apiClient.get<ValidatingReceipt[]>(`/complexes/${complexId}/receipts`).then((r) => r.data),
  /** El archivo llega como blob porque la petición lleva el token. */
  file: (complexId: string, id: string) => apiClient.get<Blob>(`/complexes/${complexId}/receipts/${id}/file`, { responseType: "blob" }).then((r) => r.data),
  validate: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/receipts/${id}/validate`),
  reject: (complexId: string, id: string, reason: string) => apiClient.post(`/complexes/${complexId}/receipts/${id}/reject`, { reason }),
  hold: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/receipts/${id}/hold`),
  undo: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/receipts/${id}/undo`),
};

/** A5 Estado de cuenta (CU-1.02.09). Endpoints de rexi-backend › UnitAccountsController. */
export const unitAccountService = {
  units: (complexId: string) => apiClient.get<UnitOption[]>(`/complexes/${complexId}/accounts`).then((r) => r.data),
  get: (complexId: string, unitId: string) => apiClient.get<UnitAccount>(`/complexes/${complexId}/accounts/${unitId}`).then((r) => r.data),
  register: (complexId: string, unitId: string, body: RegisterPaymentInput) =>
    apiClient.post<RegisterPaymentResult>(`/complexes/${complexId}/accounts/${unitId}/payments`, body).then((r) => r.data),
  /** CU-1.02.10: anula un pago aplicado con motivo. */
  void: (complexId: string, unitId: string, paymentId: string, reason: string) =>
    apiClient.post<VoidPaymentResult>(`/complexes/${complexId}/accounts/${unitId}/payments/${paymentId}/void`, { reason }).then((r) => r.data),
  /** CU-1.02.11: PDF del recibo de un pago aplicado. */
  receipt: (complexId: string, unitId: string, paymentId: string, code: string) =>
    apiClient
      .get<Blob>(`/complexes/${complexId}/accounts/${unitId}/payments/${paymentId}/receipt`, { responseType: "blob" })
      .then((r) => guardarArchivo(r.data, `recibo-${code}.pdf`)),
  resendReceipt: (complexId: string, unitId: string, paymentId: string) =>
    apiClient.post(`/complexes/${complexId}/accounts/${unitId}/payments/${paymentId}/receipt/resend`).then(() => undefined),
  /** CU-1.02.11: paz y salvo de una unidad con saldo 0. */
  clearance: (complexId: string, unitId: string, unit: string) =>
    apiClient.get<Blob>(`/complexes/${complexId}/accounts/${unitId}/clearance`, { responseType: "blob" }).then((r) => guardarArchivo(r.data, `paz-y-salvo-${unit}.pdf`)),
};

/** A5 Cuotas extraordinarias. Endpoints de rexi-backend › ExtraordinaryFeesController. */
export const extraordinaryService = {
  list: (complexId: string) => apiClient.get<ExtraordinaryFee[]>(`/complexes/${complexId}/extraordinary-fees`).then((r) => r.data),
  /** Cuánto pagaría cada unidad; no guarda nada. */
  preview: (complexId: string, split: ExtraordinarySplit, amount: number) =>
    apiClient.post<ExtraordinaryPreview>(`/complexes/${complexId}/extraordinary-fees/preview`, { split, amount }).then((r) => r.data),
  create: (complexId: string, body: ExtraordinaryFeeInput) =>
    apiClient.post<ExtraordinaryFee>(`/complexes/${complexId}/extraordinary-fees`, body).then((r) => r.data),
  update: (complexId: string, id: string, body: ExtraordinaryFeeInput) =>
    apiClient.put<ExtraordinaryFee>(`/complexes/${complexId}/extraordinary-fees/${id}`, body).then((r) => r.data),
  cancel: (complexId: string, id: string, reason?: string) =>
    apiClient.post<ExtraordinaryFee>(`/complexes/${complexId}/extraordinary-fees/${id}/cancel`, { reason }).then((r) => r.data),
};
