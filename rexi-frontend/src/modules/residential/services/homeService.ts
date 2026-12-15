import { apiClient } from "@/services/api";

/** C6 Mi hogar (rexi-backend › MyHomeController, E06 › CU-1.06.06 a .10). */
export interface FamilyMember {
  id: string;
  name: string;
  document: string;
}

export interface HomeTenant {
  id: string;
  name: string;
  email: string;
  contractStart: string | null;
  contractEnd: string | null;
  activated: boolean;
}

export interface MyHome {
  unitId: string;
  unit: string;
  units: { id: string; label: string }[];
  name: string;
  relation: "owner" | "tenant";
  livesInUnit: boolean;
  contractEnd: string | null;
  family: FamilyMember[];
  tenant: HomeTenant | null;
  steps: { step: "vehicle" | "family" | "tenant"; done: boolean }[];
}

export interface TenantInput {
  name: string;
  document: string;
  email: string;
  start: string;
  end: string;
}

const base = (unitId: string) => `/me/home/${unitId}`;

export const homeService = {
  get: (unitId?: string) => apiClient.get<MyHome>("/me/home", { params: unitId ? { unitId } : undefined }).then((r) => r.data),
  addFamily: (unitId: string, name: string, document: string) =>
    apiClient.post<FamilyMember>(`${base(unitId)}/family`, { name, document, authorized: true }).then((r) => r.data),
  removeFamily: (unitId: string, id: string) => apiClient.delete(`${base(unitId)}/family/${id}`).then(() => undefined),
  restoreFamily: (unitId: string, id: string) => apiClient.post(`${base(unitId)}/family/${id}/restore`).then(() => undefined),
  inviteTenant: (unitId: string, input: TenantInput) =>
    apiClient.post<{ outcome: "invited" | "added"; residentId: string; name: string; email: string }>(`${base(unitId)}/tenant`, input).then((r) => r.data),
  hasAccount: (unitId: string, email: string) => apiClient.get<boolean>(`${base(unitId)}/tenant/has-account`, { params: { email } }).then((r) => r.data),
  extend: (unitId: string, end: string) => apiClient.put<HomeTenant>(`${base(unitId)}/tenant/contract`, { end }).then((r) => r.data),
  resend: (unitId: string) => apiClient.post(`${base(unitId)}/tenant/invitation`).then(() => undefined),
  retire: (unitId: string) => apiClient.post(`${base(unitId)}/tenant/retire`).then(() => undefined),
};
