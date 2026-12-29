/** Reporte de novedades (openspec/changes/reportes-novedades-ia). Espejo de rexi-backend › Rexi.Application/Incidents. */
export type IncidentStatus = "new" | "inReview" | "attended" | "discarded";
export type IncidentCategory = "unclassified" | "maintenance" | "security" | "noise" | "leak" | "other";
export type IncidentPriority = "unclassified" | "low" | "medium" | "high" | "urgent";
export type PrioritySource = "none" | "rules" | "ai" | "person";
export type IncidentEventKind = "reported" | "priorityChanged" | "inReview" | "attended" | "discarded" | "note" | "undone";

export interface IncidentRow {
  id: string;
  code: string;
  location: string;
  description: string;
  status: IncidentStatus;
  category: IncidentCategory;
  priority: IncidentPriority;
  prioritySource: PrioritySource;
  explanation: string | null;
  reportedBy: string;
  reportedFrom: "resident" | "gate";
  hasPhoto: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface IncidentEvent {
  at: string;
  kind: IncidentEventKind;
  by: string;
  detail: string | null;
}

export interface IncidentDetail {
  incident: IncidentRow;
  suggestedCategory: IncidentCategory | null;
  suggestedPriority: IncidentPriority | null;
  priorityChangedBy: string | null;
  events: IncidentEvent[];
}

export interface IncidentPage {
  items: IncidentRow[];
  total: number;
  page: number;
  pageSize: number;
}

/** Lo que ve quien reportó: estado y la última nota, sin prioridad. */
export interface MyIncident {
  id: string;
  code: string;
  location: string;
  description: string;
  status: IncidentStatus;
  lastNote: string | null;
  createdAt: string;
}
