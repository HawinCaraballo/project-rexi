/** Multas (openspec/specs/fines). Espejo de rexi-backend › Rexi.Application/Fines. */
export type FineStatus = "pendingApproval" | "approved" | "inAppeal" | "final" | "charged" | "rejected" | "dismissed" | "annulled";

export type FineEventKind =
  | "proposed"
  | "approved"
  | "rejected"
  | "appealed"
  | "appealAccepted"
  | "appealRejected"
  | "becameFinal"
  | "charged"
  | "released"
  | "annulled"
  | "undone";

export interface FineRow {
  id: string;
  unit: string;
  offense: string;
  status: FineStatus;
  amount: number | null;
  proposedAt: string;
  approvedAt: string | null;
  appealDeadline: string | null;
  proposedBy: string;
  appealedAt: string | null;
  appealReason: string | null;
  hasAppealFile: boolean;
  hasEvidence: boolean;
}

export interface FineEvent {
  at: string;
  kind: FineEventKind;
  by: string;
  reason: string | null;
}

export interface FineDetail {
  id: string;
  unit: string;
  offense: string;
  description: string;
  status: FineStatus;
  amount: number | null;
  proposedBy: string;
  proposedAt: string;
  approvedAt: string | null;
  appealDeadline: string | null;
  decisionReason: string | null;
  appealReason: string | null;
  appealedAt: string | null;
  appealResolution: string | null;
  hasEvidence: boolean;
  hasAppealFile: boolean;
  canAppeal: boolean;
  events: FineEvent[];
}

export interface FineList {
  page: { items: FineRow[]; page: number; pageSize: number; totalCount: number };
  pendingApproval: number;
}

export interface FineItem {
  offense: string;
  amount: number;
}
