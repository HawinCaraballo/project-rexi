import { apiClient } from "@/services/api";

/** Invitación vista sin sesión (E06 › CU-1.06.04). */
export interface Invitation {
  status: "valid" | "expired" | "used";
  name: string;
  complex: string;
  complexNit: string;
  unit: string;
  relation: "owner" | "tenant";
  email: string;
  maskedEmail: string;
  hasAccount: boolean;
}

const base = (token: string) => `/invitations/${encodeURIComponent(token)}`;

export const invitationService = {
  get: (token: string) => apiClient.get<Invitation>(base(token)).then((r) => r.data),
  activate: (token: string, password: string) => apiClient.post<{ email: string }>(`${base(token)}/activate`, { acceptsData: true, password }).then((r) => r.data),
  addUnit: (token: string, password: string) => apiClient.post<{ email: string }>(`${base(token)}/add-unit`, { password }).then((r) => r.data),
  renew: (token: string) => apiClient.post<{ maskedEmail: string }>(`${base(token)}/renew`).then((r) => r.data),
  report: (token: string) => apiClient.post(`${base(token)}/report`).then(() => undefined),
  decline: (token: string) => apiClient.post(`${base(token)}/decline`).then(() => undefined),
};
