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
  /** Se registró sin conexión y subió después. */
  offline?: boolean;
  /** Por qué chocó al sincronizar (CU-1.09.12). */
  review?: string | null;
  reviewed?: boolean;
}

/** Lista descargada (CU-1.09.11): lo mínimo para seguir sin internet. Sin documentos, teléfonos ni mora. */
export interface OfflineList {
  downloadedAt: string;
  expiresAt: string;
  units: GateUnitOption[];
  vehicles: { id: string; unitId: string; plate: string; inside: boolean }[];
  visits: OfflineVisit[];
}

export interface OfflineVisit {
  id: string;
  unitId: string;
  name: string;
  plate: string | null;
  code: string;
  /** Null si no está adentro. */
  enteredAt: string | null;
  /** Ratos en que puede entrar. */
  windows: { from: string; until: string }[];
}

export type OfflineEventKind = "vehicleEntry" | "vehicleExit" | "visitEntry" | "visitExit" | "quick" | "resident" | "denied" | "emergency";

/** Un registro hecho sin conexión. `localId` lo pone el equipo: enviarlo dos veces no lo duplica. */
export interface OfflineEvent {
  localId: string;
  kind: OfflineEventKind;
  at: string;
  guardId: string;
  /** Vehículo o visita; en la salida de una visita que tampoco ha subido, el `localId` de su entrada. */
  refId?: string;
  unitId?: string;
  name?: string;
  plate?: string;
  durationHours?: number;
  note?: string;
}

/** Lo que chocó al sincronizar y espera a la administración. */
export interface GateReview {
  id: string;
  kind: GateEventKind;
  who: string;
  unit: string;
  at: string;
  review: string;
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
