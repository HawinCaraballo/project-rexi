import { apiClient } from "@/services/api";
import type { ImportPreview } from "../types";

/** Descarga un archivo que la API devuelve como blob, con el nombre dado. */
function guardarArchivo(blob: Blob, nombre: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = nombre;
  a.click();
  URL.revokeObjectURL(url);
}

/** Importar la estructura desde Excel o CSV. Endpoints de rexi-backend › ImportsController. */
export const importService = {
  downloadTemplate: (complexId: string) =>
    apiClient.get<Blob>(`/complexes/${complexId}/structure-template`, { responseType: "blob" }).then((r) => guardarArchivo(r.data, "plantilla-estructura.xlsx")),
  upload: (complexId: string, file: File) => {
    const form = new FormData();
    form.append("file", file);
    // Sin esto axios convertiría el FormData a JSON (el cliente manda JSON por defecto).
    return apiClient.post<ImportPreview>(`/complexes/${complexId}/imports`, form, { headers: { "Content-Type": "multipart/form-data" } }).then((r) => r.data);
  },
  /** Vista previa pendiente; null si no hay. */
  draft: (complexId: string) =>
    apiClient
      .get<ImportPreview>(`/complexes/${complexId}/imports/draft`)
      .then((r) => r.data)
      .catch((e: { status?: number }) => {
        if (e.status === 404) return null;
        throw e;
      }),
  confirm: (id: string) => apiClient.post<ImportPreview>(`/imports/${id}/confirm`).then((r) => r.data),
  discard: (id: string) => apiClient.delete(`/imports/${id}`).then(() => undefined),
  downloadErrorRows: (id: string) =>
    apiClient.get<Blob>(`/imports/${id}/error-rows`, { responseType: "blob" }).then((r) => guardarArchivo(r.data, "filas-con-error.csv")),
};
