import { apiClient } from "@/services/api";
import type { DocumentDetail, DocumentRow, MyDocument } from "../types";

const multipart = { headers: { "Content-Type": "multipart/form-data" } };
const abrir = (url: string) => window.open(url, "_blank", "noopener");

/** Administradora. Cada función es un endpoint del backend. Multipart: title, kind, version, effectiveFrom y file (PDF, 20 MB). */
export const documentService = {
  list: (complexId: string) => apiClient.get<DocumentRow[]>(`/complexes/${complexId}/documents`).then((r) => r.data),
  one: (complexId: string, id: string) => apiClient.get<DocumentDetail>(`/complexes/${complexId}/documents/${id}`).then((r) => r.data),
  upload: (complexId: string, form: FormData) => apiClient.post<DocumentDetail>(`/complexes/${complexId}/documents`, form, multipart).then((r) => r.data),
  /** Multipart: version, effectiveFrom y file. Pasa a vigente y la anterior queda en el historial. */
  addVersion: (complexId: string, id: string, form: FormData) =>
    apiClient.post<DocumentDetail>(`/complexes/${complexId}/documents/${id}/versions`, form, multipart).then((r) => r.data),
  retire: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/documents/${id}/retire`).then(() => undefined),
  /** Deshace el retiro, en el primer minuto. */
  undoRetire: (complexId: string, id: string) => apiClient.post(`/complexes/${complexId}/documents/${id}/undo`).then(() => undefined),
  /** Descarga con la sesión y abre el PDF (el vigente, o una versión anterior). */
  open: async (complexId: string, id: string, versionId?: string) => {
    const r = await apiClient.get<Blob>(`/complexes/${complexId}/documents/${id}/file`, { params: { versionId }, responseType: "blob" });
    abrir(URL.createObjectURL(r.data));
  },
};

/** Residente: lo vigente de su conjunto. */
export const myDocumentService = {
  list: () => apiClient.get<MyDocument[]>("/me/documents").then((r) => r.data),
  open: async (id: string) => {
    const r = await apiClient.get<Blob>(`/me/documents/${id}/file`, { responseType: "blob" });
    abrir(URL.createObjectURL(r.data));
  },
};
