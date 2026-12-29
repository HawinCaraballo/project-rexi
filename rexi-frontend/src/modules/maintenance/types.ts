/** Tickets de mantenimiento y preventivo (openspec/changes/tickets-mantenimiento). Espejo de rexi-backend › Rexi.Application/Maintenance. */
export type TicketStatus = "new" | "assigned" | "inProgress" | "resolved" | "closed";
export type TicketEventKind = "created" | "assigned" | "started" | "resolved" | "closed" | "reopened" | "note" | "undone";

export interface TicketRow {
  id: string;
  code: string;
  area: string;
  description: string;
  status: TicketStatus;
  provider: string | null;
  requestedBy: string;
  preventive: boolean;
  hasPhoto: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface TicketEvent {
  at: string;
  kind: TicketEventKind;
  by: string;
  detail: string | null;
}

export interface TicketDetail {
  ticket: TicketRow;
  reopenedCount: number;
  events: TicketEvent[];
}

export interface TicketPage {
  items: TicketRow[];
  total: number;
  page: number;
  pageSize: number;
}

export interface AreaCount {
  area: string;
  tickets: number;
}

/** Lo que ve quien pidió el mantenimiento: sin proveedor ni bitácora completa. */
export interface MyTicket {
  id: string;
  code: string;
  area: string;
  description: string;
  status: TicketStatus;
  lastNote: string | null;
  hasPhoto: boolean;
  canConfirm: boolean;
  canReopen: boolean;
  createdAt: string;
}

export interface Provider {
  id: string;
  name: string;
  specialty: string;
  contact: string;
  active: boolean;
}

export type PeriodUnit = "days" | "months" | "years";
export type TaskState = "active" | "paused" | "retired";

export interface PreventiveTask {
  id: string;
  area: string;
  description: string;
  every: number;
  unit: PeriodUnit;
  nextDate: string;
  state: TaskState;
}

export interface TaskInput {
  area: string;
  description: string;
  every: number;
  unit: PeriodUnit;
  nextDate: string;
}
