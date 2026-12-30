import { turnos, vigilantePorId } from "@/app/[locale]/administradora/porteria/datos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { apiClient } from "@/services/api";
import type { PagedResult } from "@/types/api";
import type { GateShift, GateShiftRow, GateShiftStatus } from "../types";

const EQUIPO = "rexi-equipo-caseta";
let sinGuardar: string | null = null;

/** Id al azar de este equipo, para que un turno nuevo cierre solo el que quedó abierto aquí. No identifica a nadie. */
function equipo(): string {
  try {
    const guardado = localStorage.getItem(EQUIPO);
    if (guardado) return guardado;
    const nuevo = crypto.randomUUID();
    localStorage.setItem(EQUIPO, nuevo);
    return nuevo;
  } catch {
    // Almacenamiento bloqueado: sirve mientras la pestaña siga abierta.
    return (sinGuardar ??= crypto.randomUUID());
  }
}

/** Turnos de portería (E09 › CU-1.09.10). */
export const shiftService = {
  status: () => apiClient.get<GateShiftStatus>("/gate/shift", { params: { device: equipo() } }).then((r) => r.data),
  start: () => apiClient.post<GateShift>("/gate/shifts", { device: equipo() }).then((r) => r.data),
  close: (id: string) => apiClient.post(`/gate/shifts/${id}/close`).then(() => undefined),
  list: USE_DEMO_DATA
    ? (_complexId: string, page: number, pageSize: number): Promise<PagedResult<GateShiftRow>> =>
        Promise.resolve({
          items: turnos.slice((page - 1) * pageSize, page * pageSize).map((t) => ({
            id: t.id,
            guard: vigilantePorId(t.vigilanteId)?.nombre ?? "",
            openedAt: t.abrio,
            closedAt: t.cerro ?? null,
            closure: !t.cerro ? null : t.cierre === "cambio_de_usuario" ? "userChange" : "guard",
          })),
          page,
          pageSize,
          totalCount: turnos.length,
          totalPages: Math.ceil(turnos.length / pageSize),
        })
    : (complexId: string, page: number, pageSize: number) =>
        apiClient.get<PagedResult<GateShiftRow>>(`/complexes/${complexId}/gate-shifts`, { params: { page, pageSize } }).then((r) => r.data),
};
