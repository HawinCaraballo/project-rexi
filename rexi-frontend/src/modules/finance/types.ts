import type { FineItem } from "@/modules/fines/types";
/** Contratos de cuotas (E02). Espejo de rexi-backend › Rexi.Application/Finance/FinanceContracts.cs. */

export type FeeStatus = "draft" | "sent" | "voided";

/** Dónde se corrige un requisito que falta. */
export type FeeFix = "estructura" | "datos-del-conjunto" | "importar";

export interface FeeRequirement {
  code: string;
  message: string;
  fix: FeeFix;
}

export interface FeeRequirements {
  ready: boolean;
  reasons: FeeRequirement[];
}

export interface FeePreviewRow {
  unitId: string;
  towerName: string;
  number: string;
  base: number;
  parking: number;
  storage: number;
  extraordinary: number;
  lateInterest: number;
  creditApplied: number;
  total: number;
  /** Sale del vínculo residente–unidad; sin vínculo, null. */
  ownerName: string | null;
}

export interface FeePreview {
  period: string;
  dueDate: string;
  unitsInComplex: number;
  alreadyGenerated: number;
  existingStatus: FeeStatus | null;
  rows: FeePreviewRow[];
  totalAmount: number;
  withLateInterest: number;
}

export interface FeeAdjustment {
  unitId: string;
  total: number;
  reason: string;
}

export interface GenerateFeesInput {
  period: string;
  dueDate?: string;
  adjustments?: FeeAdjustment[];
}

export interface GenerateFeesResult {
  period: string;
  dueDate: string;
  created: number;
  skipped: number;
  adjusted: number;
  totalAmount: number;
  status: FeeStatus;
}

export interface Fee {
  id: string;
  unitId: string;
  towerName: string;
  number: string;
  period: string;
  dueDate: string;
  calculatedTotal: number;
  total: number;
  adjusted: boolean;
  adjustmentReason: string | null;
  status: FeeStatus;
  extraordinaryItems?: ExtraordinaryItem[];
  fine?: number;
  fineItems?: FineItem[];
  /** Canon de zonas comunes de las reservas realizadas que esta cuota cobra. */
  zoneFee?: number;
  zoneFeeItems?: { zone: string; date: string; amount: number }[];
}

/** Envío de recibos (CU-1.02.05): «n de total». */
export type ReceiptDispatchStatus = "idle" | "sending" | "completed" | "cancelled";

export interface ReceiptDispatch {
  period: string;
  total: number;
  sent: number;
  status: ReceiptDispatchStatus;
}

/** C2 Mi cuenta (CU-1.02.06). Espejo de rexi-backend › Finance/MyAccount.cs. */
export type AccountStatus = "paid" | "pending" | "overdue" | "inValidation";

export interface AccountFee {
  id: string;
  period: string;
  dueDate: string;
  base: number;
  parking: number;
  storage: number;
  extraordinary: number;
  lateInterest: number;
  creditApplied: number;
  total: number;
  pending: number;
  overdue: boolean;
  /** Cada extraordinaria que suma a esta cuota, con su nombre. */
  extraordinaryItems?: ExtraordinaryItem[];
  /** Multas firmes que suman a esta cuota (cada una con su falta). */
  fine?: number;
  fineItems?: FineItem[];
  /** Canon de zonas comunes de las reservas realizadas que esta cuota cobra. */
  zoneFee?: number;
  zoneFeeItems?: { zone: string; date: string; amount: number }[];
  /** Cómo se calculó el interés de mora que cobra esta cuota. */
  lateInterestItems?: LateInterestLine[] | null;
}

/** Espejo de rexi-backend › Finance/LateInterest.cs. */
export type LateInterestKind = "off" | "monthlyPercent" | "fixedPerDay";

export interface LateInterest {
  kind: LateInterestKind;
  value: number;
  startsOn: string | null;
  reminderDays: number;
  /** Tasa máxima legal mensual; null si aún no está definida. */
  maxMonthlyPercent: number | null;
}

export interface SaveLateInterestInput {
  kind: LateInterestKind;
  value?: number;
  reminderDays?: number;
}

export interface LateInterestLine {
  sourceFeeId: string;
  period: string;
  from: string;
  to: string;
  days: number;
  base: number;
  kind: LateInterestKind;
  value: number;
  amount: number;
}

export interface Account {
  unitId: string;
  towerName: string;
  number: string;
  relation: "owner" | "tenant";
  status: AccountStatus;
  balanceDue: number;
  overdueCount: number;
  fees: AccountFee[];
  /** Suma de los comprobantes en validación (CU-1.02.07); no cambia el saldo. */
  validatingAmount: number;
  /** Último comprobante rechazado, si es lo último que pasó (CU-1.02.07-04). */
  lastRejected: { amount: number; reason: string } | null;
  /** Lo aplicado que sobra después de cubrir las cuotas. */
  creditBalance: number;
  /** Último pago anulado, si nada pasó después (CU-1.02.10-03). */
  lastVoided: { amount: number; paidOn: string; reason: string } | null;
  /** Reglas de mora que afectan a la unidad (Mi cuenta y el estado de cuenta de la administradora). */
  arrears?: AccountArrears | null;
  /** Interés corrido sin cobrar: se suma a la próxima cuota. */
  pendingLateInterest?: { amount: number; cutOff: string; lines: LateInterestLine[] } | null;
  /** Hay una pasarela activa: se ofrece «Pagar en línea». */
  onlinePayment?: boolean;
}

/** Pago en línea. Espejo de rexi-backend › Finance/OnlinePaymentContracts.cs. */
export type OnlinePaymentStatus = "pending" | "approved" | "failed";

export interface OnlinePayment {
  reference: string;
  amount: number;
  status: OnlinePaymentStatus;
  /** Página del proveedor donde se paga. */
  checkoutUrl: string | null;
  /** Consecutivo del recibo, cuando ya se aplicó. */
  receiptCode: string | null;
}

/** Regla de mora que el residente siente (E09). */
export type ResidentArrearsRule = "bloquear-reservas" | "bloquear-visitantes";

/**
 * Mora del residente en Mi cuenta (CU-1.02.06-03 y -04): reglas activas, las que bloquean hoy, las suspendidas por un
 * comprobante en validación y las que vienen tras el aviso previo, desde `appliesFrom`.
 */
export interface AccountArrears {
  overdueToBlock: number;
  noticeDays: number;
  rules: ResidentArrearsRule[];
  blocked: ResidentArrearsRule[];
  suspended: ResidentArrearsRule[];
  upcoming: ResidentArrearsRule[];
  appliesFrom: string | null;
}

export interface SubmitReceiptInput {
  file: File;
  amount: number;
  /** yyyy-MM-dd */
  paidOn: string;
  /** Vacío: «Varias cuotas». */
  feeId?: string;
}

/** Código del 409 cuando faltan requisitos; trae `reasons` como extensión del ProblemDetails. */
export const FEES_BLOCKED = "requisitos-pendientes";

/** A5 Comprobantes por validar (CU-1.02.08). Espejo de rexi-backend › Finance/ReceiptReview.cs. */
export type PaymentMethod = "consignment" | "transfer" | "cash";

export interface ValidatingReceipt {
  id: string;
  unitId: string;
  towerName: string;
  number: string;
  reportedByName: string;
  /** yyyy-MM de las cuotas que paga. */
  periods: string[];
  paidOn: string;
  amount: number;
  method: PaymentMethod | null;
  reference: string | null;
  daysWaiting: number;
  onHoldForBank: boolean;
  duplicateReference: boolean;
  hasFile: boolean;
}

/** A5 Estado de cuenta (CU-1.02.09). Espejo de rexi-backend › Finance/UnitAccount.cs. */
export interface UnitOption {
  unitId: string;
  towerName: string;
  number: string;
  ownerName: string | null;
}

export type PaymentStatus = "inValidation" | "applied" | "rejected" | "voided";

export interface PaymentRow {
  id: string;
  paidOn: string;
  status: PaymentStatus;
  origin: "residentReceipt" | "direct" | "gateway";
  method: PaymentMethod | null;
  reference: string | null;
  amount: number;
  rejectionReason: string | null;
  periods: string[];
  voidReason: string | null;
  /** Anular este pago aplicado deja la unidad en mora (CU-1.02.10-02). */
  voidReturnsArrears: boolean;
  /** Consecutivo del recibo (RC-0001); solo los pagos que se aplicaron tienen. */
  receiptCode: string | null;
  /** Multas de las cuotas que cubre el pago, para la línea «Multas» del recibo. */
  fine?: number;
  fineItems?: FineItem[] | null;
}

export interface VoidPaymentResult {
  returnedToArrears: boolean;
  account: UnitAccount;
}

export interface UnitAccount {
  account: Account;
  ownerName: string | null;
  payments: PaymentRow[];
}

export interface RegisterPaymentInput {
  amount: number;
  paidOn: string;
  method: PaymentMethod;
  reference?: string;
}

export interface RegisterPaymentResult {
  outcome: "exact" | "over";
  amount: number;
  creditBalance: number;
  account: UnitAccount;
}

/** Cuotas extraordinarias. Espejo de rexi-backend › Rexi.Application/Finance/ExtraordinaryFees.cs. */
export interface ExtraordinaryItem {
  name: string;
  amount: number;
}

export type ExtraordinarySplit = "byCoefficient" | "fixedPerUnit";
export type ExtraordinaryStatus = "active" | "charged" | "cancelled";

export interface ExtraordinaryFee {
  id: string;
  name: string;
  reason: string | null;
  actReference: string | null;
  chargeDate: string;
  period: string;
  split: ExtraordinarySplit;
  /** Total a repartir (por coeficiente) o valor de cada unidad (fijo). */
  amount: number;
  totalAmount: number;
  units: number;
  status: ExtraordinaryStatus;
  cancelReason: string | null;
  canEdit: boolean;
  canCancel: boolean;
}

/** Cuánto pagaría cada unidad, sin guardar nada. */
export interface ExtraordinaryPreview {
  totalAmount: number;
  rows: { unitId: string; towerName: string; number: string; amount: number }[];
}

export interface ExtraordinaryFeeInput {
  name: string;
  reason?: string;
  actReference?: string;
  chargeDate: string;
  split: ExtraordinarySplit;
  amount: number;
}
