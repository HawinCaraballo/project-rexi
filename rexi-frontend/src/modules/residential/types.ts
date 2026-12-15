/**
 * Tipos de la API de estructura (rexi-backend › Residential/Dtos). Los coeficientes van en porcentaje
 * (2.8125 = 2,8125 %). Los enums llegan como texto en camelCase.
 */
export type FeeMethod = "coefficient" | "fixed";
export type StructureStatus = "ready" | "empty" | "unbalanced";

export interface ComplexListItem {
  id: string;
  name: string;
  city: string;
  units: number;
  structureStatus: StructureStatus;
}

export interface Complex {
  id: string;
  name: string;
  nit: string;
  address: string;
  city: string;
  feeMethod: FeeMethod;
  annualBudget: number | null;
  fixedMonthlyFee: number | null;
  paymentDeadlineDay: number;
}

export type ComplexInput = Omit<Complex, "id">;

export interface Tower {
  id: string;
  name: string;
  floors: number;
  units: number;
}

export interface Unit {
  id: string;
  towerId: string;
  towerName: string;
  number: string;
  floor: number | null;
  areaSqm: number | null;
  coefficient: number | null;
  parkingCoefficient: number;
  storageCoefficient: number;
  assignedParking: number;
  parkingSlots: string[];
  storage: string | null;
}

export interface UnitInput {
  floor: number | null;
  areaSqm: number | null;
  coefficient: number | null;
  parkingCoefficient: number;
  storageCoefficient: number;
  assignedParking: number;
  parkingSlots: string[];
  storage: string | null;
  /** «Guardar de todos modos». */
  confirmUnbalanced: boolean;
}

export interface CreateUnitInput extends UnitInput {
  towerId: string | null;
  newTowerName: string | null;
  number: string;
}

export interface Structure {
  complex: Complex;
  status: StructureStatus;
  towers: Tower[];
  unitCount: number;
  coefficientSum: number;
  warnings: { coefficientsUnbalanced: boolean; feeValueMissing: boolean };
  units: { items: Unit[]; page: number; pageSize: number; totalCount: number; totalPages: number };
  /** Filas con error que la última importación dejó sin cargar (CU-1.01.06-05). */
  pendingImport?: { importId: string; rows: number } | null;
}

/** 409 de la API cuando un cambio descuadra los coeficientes (H10). */
export const UNBALANCED = "coeficientes-descuadrados";

/** Etiqueta corta de la unidad, como en el prototipo: «A-101» si la torre se llama «Torre A». */
export function unitLabel(u: Pick<Unit, "towerName" | "number">): string {
  const torre = u.towerName.replace(/^torre\s+/i, "");
  return `${torre}-${u.number}`;
}

// ── Importar la estructura (CU-1.01.03 a .05) ───────────────────────────

export interface ImportUnit {
  row: number;
  towerName: string;
  number: string;
  floor: number | null;
  areaSqm: number | null;
  coefficient: number | null;
  /** Texto original cuando el coeficiente vino en decimal («Leído de 0,028125»). */
  coefficientReadFrom: string | null;
  parkingCoefficient: number;
  storageCoefficient: number;
  assignedParking: number;
  parkingSlots: string[];
  storage: string | null;
}

export interface ImportPreview {
  id: string;
  complexId: string;
  fileName: string;
  status: "draft" | "confirmed" | "discarded";
  feeMethod: FeeMethod;
  totalRows: number;
  newTowers: string[];
  newUnits: ImportUnit[];
  updates: { row: number; towerName: string; number: string; changes: string[] }[];
  unchanged: number;
  errors: { row: number; towerName: string | null; number: string | null; reason: string }[];
  missingInFile: { towerName: string; number: string }[];
  coefficientSum: number;
  balanced: boolean;
  annualBudget: number | null;
  summary: {
    towersCreated: number;
    unitsCreated: number;
    unitsUpdated: number;
    pendingErrors: number;
    unitsInComplex: number;
    coefficientSum: number;
    balanced: boolean;
  } | null;
  uploadedAt: string;
}
