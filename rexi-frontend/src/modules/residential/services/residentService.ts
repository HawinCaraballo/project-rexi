import { apiClient } from "@/services/api";
import type { PagedResult } from "@/types/api";
import type { ChangeOwnerInput, OwnerChangeInfo, CreateOwnerInput, CreateOwnerResult, InvitationSent, ResidentDetail, ResidentListParams, ResidentMatch, ResidentRow, ResidentUnitOption } from "../residents";

const base = (complexId: string) => `/complexes/${complexId}/residents`;

export const residentService = {
  list: (complexId: string, params: ResidentListParams) => apiClient.get<PagedResult<ResidentRow>>(base(complexId), { params }).then((r) => r.data),
  units: (complexId: string) => apiClient.get<ResidentUnitOption[]>(`${base(complexId)}/units`).then((r) => r.data),
  /** `null` si el correo no es de nadie del conjunto (204). */
  byEmail: (complexId: string, email: string) =>
    apiClient.get<ResidentMatch | "">(`${base(complexId)}/by-email`, { params: { email } }).then((r) => (r.data ? r.data : null)),
  create: (complexId: string, input: CreateOwnerInput) => apiClient.post<CreateOwnerResult>(base(complexId), input).then((r) => r.data),
  get: (complexId: string, id: string) => apiClient.get<ResidentDetail>(`${base(complexId)}/${id}`).then((r) => r.data),
  resend: (complexId: string, id: string) => apiClient.post<InvitationSent>(`${base(complexId)}/${id}/invitation`).then((r) => r.data),
  ownerChange: (complexId: string, unitId: string) => apiClient.get<OwnerChangeInfo>(`${base(complexId)}/units/${unitId}/owner-change`).then((r) => r.data),
  changeOwner: (complexId: string, unitId: string, input: ChangeOwnerInput) =>
    apiClient.post<{ outcome: "invited" | "noAccount" | "added"; residentId: string; name: string }>(`${base(complexId)}/units/${unitId}/owner-change`, input).then((r) => r.data),
  revoke: (complexId: string, id: string) => apiClient.post(`${base(complexId)}/${id}/revoke`).then(() => undefined),
  changeEmail: (complexId: string, id: string, email: string) => apiClient.put<InvitationSent>(`${base(complexId)}/${id}/email`, { email }).then((r) => r.data),
};
