import { apiClient } from "@/services/api";
import type { AssemblyReport, SeccionInforme } from "../types";

/** A7 Informe de asamblea: cifras del periodo y su PDF con las notas. */
export const reportService = {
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
