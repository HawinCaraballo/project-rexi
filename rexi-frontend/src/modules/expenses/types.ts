/** Control de gastos (openspec/changes/control-de-gastos). Espejo de rexi-backend › Rexi.Application/Expenses. */
export type ExpenseStatus = "active" | "voided";

export type ExpenseEventKind = "created" | "edited" | "voided" | "undone";

export interface ExpenseCategory {
  id: string;
  name: string;
}

export interface Expense {
  id: string;
  categoryId: string;
  category: string;
  description: string;
  supplier: string;
  /** AAAA-MM-DD. */
  date: string;
  amount: number;
  status: ExpenseStatus;
  hasSupport: boolean;
  voidReason: string | null;
  /** Gasto activo en una categoría sin presupuesto ese año. */
  noBudget: boolean;
}

export interface ExpenseEvent {
  at: string;
  kind: ExpenseEventKind;
  by: string;
  detail: string | null;
}

export interface ExpenseDetail {
  expense: Expense;
  events: ExpenseEvent[];
}

export interface ExpenseList {
  page: { items: Expense[]; page: number; pageSize: number; totalCount: number };
  /** Suma de los gastos activos del filtro, no solo de la página. */
  total: number;
}

export interface BudgetRow {
  categoryId: string;
  category: string;
  budgeted: number;
  executed: number;
  available: number;
  percent: number | null;
  noBudget: boolean;
}

export interface Budget {
  year: number;
  rows: BudgetRow[];
  totalBudgeted: number;
  totalExecuted: number;
}

export type ReserveKind = "percent" | "fixed";

export interface ReserveSetting {
  kind: ReserveKind;
  value: number;
}

export interface CategoryAmount {
  categoryId: string;
  category: string;
  amount: number;
}

export interface ExpenseMonth {
  month: string;
  total: number;
  collected: number;
  byCategory: CategoryAmount[];
}

export interface ExpenseReport {
  from: string;
  to: string;
  months: ExpenseMonth[];
  byCategory: CategoryAmount[];
  total: number;
  totalCollected: number;
  reserve: { kind: ReserveKind; value: number; months: { month: string; contribution: number; balance: number }[]; balance: number } | null;
}
