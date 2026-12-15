/** E04 Visitante con QR: tipos de rexi-backend › MyVisitsController. */
export type VisitKind = "oneTime" | "frequent";
export type VisitStatus = "valid" | "notYetValid" | "outsideHours" | "expired" | "cancelled";
export type VisitGroup = "upcoming" | "inside" | "frequent" | "expired";

export interface Visit {
  id: string;
  kind: VisitKind;
  visitorName: string;
  visitorDocument: string | null;
  plate: string | null;
  shortCode: string;
  qrToken: string;
  startsAt: string;
  endsAt: string | null;
  days: number[];
  from: string | null;
  to: string | null;
  endDate: string | null;
  status: VisitStatus;
  group: VisitGroup;
  enteredAt: string | null;
  exitedAt: string | null;
  /** Puntual: hasta cuándo se puede extender (24 horas desde la entrada o el inicio). */
  extendUntil: string | null;
}

export interface VisitorRules {
  maxHours: number;
  parkingTotal: number;
  parkingUsed: number;
  requireDocument: boolean;
}

/** Día (AAAA-MM-DD) y horas («HH:mm») en Bogotá. */
export interface CreateVisitInput {
  kind: VisitKind;
  visitorName: string;
  visitorDocument?: string;
  plate?: string;
  date?: string;
  time?: string;
  durationHours?: number;
  days?: number[];
  from?: string;
  to?: string;
  endDate?: string;
}
