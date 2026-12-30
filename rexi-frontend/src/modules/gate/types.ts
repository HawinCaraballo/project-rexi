/** E05 Búsqueda en portería: tipos de rexi-backend › GateController. */
export type GateOutcome = "authorized" | "onFoot" | "denied";
export type GateMatchType = "vehicle" | "visit" | "resident";

/** Un resultado ya decidido por el backend: franja, detalle, nota y qué botones ofrecer. */
export interface GateMatch {
  type: GateMatchType;
  id: string;
  unitId: string | null;
  unit: string;
  name: string;
  label: string;
  outcome: GateOutcome;
  detail: string;
  note: string | null;
  inside: boolean;
  canEnter: boolean;
  canCall: boolean;
  claimsResident: boolean;
  /** «Bloquear visitantes por mora»: no entra, salvo una urgencia con motivo (F9a). */
  emergency: boolean;
}

export interface GateSearch {
  kind: "match" | "many" | "unit" | "none";
  query: string;
  matches: GateMatch[];
  unitId: string | null;
  suggestions: string[];
}

export interface GateUnitOption {
  id: string;
  label: string;
}

export interface GateUnit {
  id: string;
  label: string;
  residents: { name: string; role: string; phone: string | null }[];
  expected: { id: string; name: string; window: string }[];
  /** La unidad tiene los visitantes bloqueados por mora: la llamada no se registra, solo urgencias. */
  visitorsBlocked: boolean;
}

export interface GateSummary {
  visitorsInside: number;
  parkingUsed: number;
  parkingTotal: number;
  /** Encomiendas por entregar, con y sin unidad (E07). */
  parcelsPending: number;
}

/** Lo que pide acción inmediata en portería: novedad urgente, entrada por urgencia o visita por llegar. */
export interface GateAlert {
  id: string;
  kind: "incident" | "emergency" | "visit";
  text: string;
  unit: string | null;
  plate: string | null;
  /** Cuándo se registró; en una visita, su hora de llegada. */
  at: string;
}

export type GateEventKind = "entry" | "exit" | "denied" | "resident" | "correction" | "emergency" | "parcel";

export interface GateEvent {
  id: string;
  kind: GateEventKind;
  who: string;
  unit: string;
  note: string | null;
  at: string;
  /** Una corrección lo anuló: sigue en la bitácora, ya no se corrige. */
  voided: boolean;
}

/** B2 «En el conjunto»: visita adentro. */
export interface GateInside {
  id: string;
  name: string;
  unit: string;
  plate: string | null;
  enteredAt: string;
  until: string | null;
  expired: boolean;
  usesParking: boolean;
}

/** Turno de portería (E09 › CU-1.09.10). */
export interface GateShift {
  id: string;
  openedAt: string;
}

/** Cómo queda la portería: lo ven quien recibe y quien cierra. */
export interface GateHandover {
  visitorsInside: number;
  visitsOverdue: number;
  parcelsPending: number;
}

export interface GateShiftStatus {
  /** Null si aún no recibe el turno. */
  current: GateShift | null;
  /** Quién dejó su turno abierto en este equipo. */
  previousGuard: string | null;
  handover: GateHandover;
}

export type GateShiftClosure = "guard" | "userChange" | "accessReset" | "deactivated" | "expired";

export interface GateShiftRow {
  id: string;
  guard: string;
  openedAt: string;
  closedAt: string | null;
  closure: GateShiftClosure | null;
}
