/** E05 Búsqueda en portería: tipos de rexi-backend › GateController. */
export type GateOutcome = "authorized" | "onFoot" | "denied";
export type GateMatchType = "vehicle" | "visit";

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
}

export interface GateSummary {
  visitorsInside: number;
  parkingUsed: number;
  parkingTotal: number;
}

export type GateEventKind = "entry" | "exit" | "denied" | "resident" | "correction" | "emergency";

export interface GateEvent {
  id: string;
  kind: GateEventKind;
  who: string;
  unit: string;
  note: string | null;
  at: string;
}
