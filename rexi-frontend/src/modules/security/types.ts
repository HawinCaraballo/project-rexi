/** Contratos de rexi-backend › MyVehiclesController (E03). */
export type VehicleType = "car" | "motorcycle";
export type VehicleStatus = "pendingApproval" | "approved" | "rejected" | "deactivated";
export type VehicleAlert = "plateInOtherUnit" | "moreVehiclesThanParking" | "noParking" | "otherFormat";

export interface Vehicle {
  id: string;
  type: VehicleType;
  plate: string;
  brand: string;
  color: string;
  status: VehicleStatus;
  rejectionReason: string | null;
  registeredAt: string;
  alerts: VehicleAlert[];
}

export interface MyVehicles {
  towerName: string;
  number: string;
  vehicles: Vehicle[];
}

export interface RegisterVehicleInput {
  type: VehicleType;
  plate: string;
  brand: string;
  color: string;
  otherFormat: boolean;
  card: File;
}

/** Vistas de «Mostrar» en la lista de la administradora. */
export type VehicleView = "pending" | "alerts" | "approved" | "rejected" | "deactivated";

export interface AdminVehicle {
  id: string;
  unitId: string;
  towerName: string;
  number: string;
  residentName: string | null;
  type: VehicleType;
  plate: string;
  brand: string;
  color: string;
  status: VehicleStatus;
  origin: "resident" | "import";
  alerts: VehicleAlert[];
  rejectionReason: string | null;
  registeredAt: string;
}

export interface AdminVehicleDetail {
  vehicle: AdminVehicle;
  parkingSlots: string[];
  otherUnit: { vehicleId: string; towerName: string; number: string } | null;
  hasCard: boolean;
  deactivatedAt: string | null;
  deactivatedBy: "resident" | "admin" | "contractEnd" | null;
  canUndo: boolean;
  correctedAt: string | null;
  correctedReason: string | null;
}

export interface VehicleListParams {
  view: VehicleView;
  towerId?: string;
  since?: string;
  page: number;
  pageSize: number;
}

export interface BatchApproveResult {
  approved: string[];
  failed: { id: string; reason: string }[];
}

export type VehicleDecision = "approve" | "reject" | "undo" | "deactivate";

/** Corregir o editar: los mismos datos del registro, con la tarjeta opcional. */
export type UpdateVehicleInput = Omit<RegisterVehicleInput, "card"> & { card: File | null };
