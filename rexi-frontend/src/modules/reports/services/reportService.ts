import { apiClient } from "@/services/api";
import type { AssemblyReport, Dashboard, SeccionInforme } from "../types";

/** A7 Informe de asamblea: cifras del periodo y su PDF con las notas. */
export const reportService = {
  /** Panel de inicio de la administradora. */
  dashboard: (complexId: string) => apiClient.get<Dashboard>(`/complexes/${complexId}/dashboard`).then((r) => r.data),
  assembly: (complexId: string, from: string, to: string) =>
    apiClient
      .get<AssemblyReport>(`/complexes/${complexId}/reports/assembly`, {
        params: { from, to },
      })
      .then((r) => r.data),
  assemblyPdf: (
    complexId: string,
    from: string,
    to: string,
    notes: Partial<Record<SeccionInforme, string>>,
    signal?: AbortSignal,
  ) =>
    apiClient
      .post<Blob>(
        `/complexes/${complexId}/reports/assembly/pdf`,
        { from, to, notes },
        { responseType: "blob", signal },
      )
      .then((r) => r.data),
};
