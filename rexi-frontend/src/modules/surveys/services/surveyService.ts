import { apiClient } from "@/services/api";
import type { MySurvey, NewSurvey, SurveyDetail, SurveyRow } from "../types";

/** Administradora: crear, ver resultados, cerrar y cancelar. Cada función es un endpoint del backend. */
export const complexSurveyService = {
  list: (complexId: string) => apiClient.get<SurveyRow[]>(`/complexes/${complexId}/surveys`).then((r) => r.data),
  get: (complexId: string, id: string) => apiClient.get<SurveyDetail>(`/complexes/${complexId}/surveys/${id}`).then((r) => r.data),
  create: (complexId: string, body: NewSurvey) => apiClient.post<SurveyDetail>(`/complexes/${complexId}/surveys`, body).then((r) => r.data),
  close: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/surveys/${id}/close`).then(() => undefined),
  cancel: (complexId: string, id: string, reason: string) =>
    apiClient.post(`/complexes/${complexId}/surveys/${id}/cancel`, { reason }).then(() => undefined),
};

/** Residente: las encuestas de su audiencia y votar por su unidad. */
export const mySurveyService = {
  list: () => apiClient.get<MySurvey[]>("/me/surveys").then((r) => r.data),
  vote: (id: string, optionId: string, unitId?: string) => apiClient.put(`/me/surveys/${id}/vote`, { optionId, unitId }).then(() => undefined),
};
