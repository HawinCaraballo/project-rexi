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
};

/** Claves de las notas por sección, en el orden del PDF. */
export type SeccionInforme =
  "recaudo" | "cartera" | "pqrs" | "zonas" | "accesos";
