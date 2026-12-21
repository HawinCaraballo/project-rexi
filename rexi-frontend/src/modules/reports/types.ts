/** A7 Informe de asamblea (E08 › CU-1.08.09). Cada sección llega en null cuando no hay datos en el periodo. */
export type Conteo = { label: string; count: number };

export type AssemblyReport = {
  from: string;
  to: string;
  cutOff: string;
  /** Primer mes con datos del conjunto (AAAA-MM). */
  dataSince: string | null;
  collection: { billed: number; collected: number } | null;
  portfolio: {
    units: number;
    oneOverdue: number;
    twoOrMore: number;
    arrearsBalance: number;
  } | null;
  pqrs: {
    filed: number;
    averageBusinessDays: number | null;
    unanswered: number;
    overdue: number;
    byCategory: Conteo[];
  } | null;
  zones: Conteo[] | null;
  access: { visitors: number; vehicleEntries: number; parcels: number } | null;
  /** Gastos del periodo por categoría; con un solo año y presupuesto, trae también la ejecución (control-de-gastos). */
  expenses: {
    total: number;
    byCategory: { label: string; amount: number }[];
    budgeted: number | null;
    executionPercent: number | null;
  } | null;
};

/** Claves de las notas por sección, en el orden del PDF. */
export type SeccionInforme =
  "recaudo" | "cartera" | "pqrs" | "zonas" | "accesos" | "gastos";

/**
 * Panel de inicio de la administradora. `collection` trae el mes actual y los dos anteriores, del más antiguo al actual;
 * con `portfolio`, llega en null mientras el conjunto no tenga cuotas enviadas.
 */
export type Dashboard = {
  /** Mes actual (AAAA-MM). */
  month: string;
  collection: { month: string; billed: number; collected: number }[] | null;
  portfolio: NonNullable<AssemblyReport["portfolio"]> | null;
  pqrsUnanswered: number;
  pqrsOverdue: number;
  visitorsInside: number;
  visitsOverdue: number;
  parcelsPending: number;
  parcelsUncollected: number;
};
