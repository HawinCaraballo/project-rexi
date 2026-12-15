/** Residentes de la administradora (E06 › CU-1.06.01 a .03). Nombres como los DTO del backend. */
export type AccountView = "active" | "invited" | "expired" | "noAccount" | "retired";
export type AccountFilter = "all" | "notActivated" | "noAccount" | "retired";
export type ResidentRelation = "owner" | "tenant";

export interface ResidentRow {
  id: string;
  name: string;
  account: AccountView;
  unitId: string;
  unit: string;
  relation: ResidentRelation;
  document: string;
}

export interface ResidentUnitOption {
  id: string;
  label: string;
  owner: string | null;
}

export interface ResidentMatch {
  id: string;
  name: string;
  unit: string;
}

export interface CreateOwnerInput {
  requestId: string;
  name: string;
  document: string;
  phone: string;
  email: string | null;
  noEmail: boolean;
  unitIds: string[];
  livesInUnit: boolean;
}

export interface CreateOwnerResult {
  outcome: "invited" | "noAccount" | "added";
  residentId: string;
  units: string[];
  email: string | null;
}

export interface ResidentDetail {
  id: string;
  name: string;
  relation: ResidentRelation;
  unitId: string;
  unit: string;
  document: string;
  phone: string;
  email: string | null;
  livesInUnit: boolean;
  account: AccountView;
  accountAt: string;
  inviteExpiresAt: string | null;
  noAccountReason: "noEmail" | "declinedConsent" | null;
  contractEnd: string | null;
  registeredBy: string | null;
  housemates: { id: string; name: string; relation: ResidentRelation }[];
  otherUnits: string[];
  vehicles: { id: string; plate: string; status: "pendingApproval" | "approved" | "rejected" | "deactivated" }[];
  family: { name: string; document: string }[];
  visitors: { id: string; name: string; kind: "oneTime" | "frequent"; startsAt: string }[];
  balanceDue: number;
  overdueCount: number;
}

export interface InvitationSent {
  email: string;
  expiresAt: string;
}

export interface ResidentListParams {
  q?: string;
  account: AccountFilter;
  sort: "name" | "unit";
  desc: boolean;
  page: number;
  pageSize: number;
}

/** CU-1.06.11: lo que muestra «Cambiar propietario» de una unidad. */
export interface OwnerChangeInfo {
  unitId: string;
  unit: string;
  sellerId: string | null;
  sellerName: string | null;
  tenantName: string | null;
  sellerOtherUnits: string[];
  balanceDue: number;
}

export interface ChangeOwnerInput {
  requestId: string;
  saleDate: string;
  name: string;
  document: string;
  phone: string;
  email?: string;
  noEmail: boolean;
}
