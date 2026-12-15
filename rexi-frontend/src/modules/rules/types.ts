/** A8 Reglas del conjunto (E09 › CU-1.09.01 a .05). Los textos de cada regla están en `administradora/reglas/datos.ts`. */
export type RuleState = {
  id: string;
  kind: "switch" | "parameter";
  risk: "low" | "high";
  active: boolean;
  value: number;
};

export type ComplexRules = {
  /** Día de hoy en Bogotá (AAAA-MM-DD). */
  today: string;
  rules: RuleState[];
  /** Unidades con cuotas vencidas hoy y cuántas. */
  overdueUnits: { unit: string; overdue: number }[];
};

export type RuleChangeRow = {
  id: string;
  rule: string;
  change: string;
  by: string;
  at: string;
};

export type ChangeRuleInput = {
  active?: boolean;
  value?: number;
  confirmBylaws?: boolean;
  confirmAuthorization?: boolean;
};
