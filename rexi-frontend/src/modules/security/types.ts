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
