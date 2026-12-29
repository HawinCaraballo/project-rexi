import { apiClient } from "@/services/api";
import type { FineDetail, FineList, FineRow, FineStatus } from "../types";

const multipart = { headers: { "Content-Type": "multipart/form-data" } };

/** Portería: propone multas y ve las suyas (sin valores). */
export const gateFineService = {
  list: () => apiClient.get<FineRow[]>("/gate/fines").then((r) => r.data),
  /** Multipart: unitId, offense, description y photo opcional. */
  propose: (form: FormData) => apiClient.post<FineDetail>("/gate/fines", form, multipart).then((r) => r.data),
};

/** Administradora: lista, detalle, decisiones y apelaciones. */
export const complexFineService = {
  list: (complexId: string, p: { status?: FineStatus; towerId?: string; page: number; pageSize: number }) =>
    apiClient.get<FineList>(`/complexes/${complexId}/fines`, { params: p }).then((r) => r.data),
  appeals: (complexId: string) => apiClient.get<FineRow[]>(`/complexes/${complexId}/fines/appeals`).then((r) => r.data),
  get: (complexId: string, id: string) => apiClient.get<FineDetail>(`/complexes/${complexId}/fines/${id}`).then((r) => r.data),
  approve: (complexId: string, id: string, amount: number) =>
    apiClient.post(`/complexes/${complexId}/fines/${id}/approve`, { amount }).then(() => undefined),
  reject: (complexId: string, id: string, reason: string) =>
    apiClient.post(`/complexes/${complexId}/fines/${id}/reject`, { reason }).then(() => undefined),
  annul: (complexId: string, id: string, reason: string) =>
    apiClient.post(`/complexes/${complexId}/fines/${id}/annul`, { reason }).then(() => undefined),
  resolveAppeal: (complexId: string, id: string, accept: boolean, reason: string) =>
    apiClient.post(`/complexes/${complexId}/fines/${id}/appeal/${accept ? "accept" : "reject"}`, { reason }).then(() => undefined),
  /** Deshace la última decisión, en el primer minuto. */
  undo: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/fines/${id}/undo`).then(() => undefined),
  /** Descarga con la sesión y devuelve una URL temporal para abrir el archivo. */
  file: (complexId: string, id: string, appeal: boolean) =>
    apiClient
      .get<Blob>(`/complexes/${complexId}/fines/${id}/${appeal ? "appeal-file" : "evidence"}`, { responseType: "blob" })
      .then((r) => URL.createObjectURL(r.data)),
};

/** Residente: las multas de su unidad y la apelación. */
export const myFineService = {
  list: () => apiClient.get<FineRow[]>("/me/fines").then((r) => r.data),
  get: (id: string) => apiClient.get<FineDetail>(`/me/fines/${id}`).then((r) => r.data),
  /** Multipart: reason y file opcional (PDF, JPG o PNG). */
  appeal: (id: string, form: FormData) => apiClient.post(`/me/fines/${id}/appeal`, form, multipart).then(() => undefined),
};
