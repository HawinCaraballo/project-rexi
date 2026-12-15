import { apiClient } from "@/services/api";
import type { FilePqrsInput, FiledPqrs, PqrsDetail, PqrsRow } from "../types";

/** A6 PQRS (administradora) y C5 PQRS (residente). */
export const pqrsService = {
  inbox: (complexId: string) =>
    apiClient
      .get<PqrsRow[]>(`/complexes/${complexId}/pqrs`)
      .then((r) => r.data),
  get: (complexId: string, id: string) =>
    apiClient
      .get<PqrsDetail>(`/complexes/${complexId}/pqrs/${id}`)
      .then((r) => r.data),
  answer: (complexId: string, id: string, answer: boolean, text: string) =>
    apiClient
      .post(
        `/complexes/${complexId}/pqrs/${id}/${answer ? "answer" : "note"}`,
        {
          text: text || null,
        },
      )
      .then(() => undefined),
  mine: () => apiClient.get<PqrsRow[]>("/me/pqrs").then((r) => r.data),
  myOne: (id: string) =>
    apiClient.get<PqrsDetail>(`/me/pqrs/${id}`).then((r) => r.data),
  file: (input: FilePqrsInput) =>
    apiClient.post<FiledPqrs>("/me/pqrs", input).then((r) => r.data),
  confirm: (id: string) =>
    apiClient.post(`/me/pqrs/${id}/confirm`).then(() => undefined),
  undoConfirm: (id: string) =>
    apiClient.delete(`/me/pqrs/${id}/confirm`).then(() => undefined),
  reopen: (id: string, text: string) =>
    apiClient.post(`/me/pqrs/${id}/reopen`, { text }).then(() => undefined),
};
