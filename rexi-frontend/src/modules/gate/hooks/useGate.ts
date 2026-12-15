import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { gateService } from "../services/gateService";

const clave = ["gate"] as const;

export function useGateSummary(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "summary"], queryFn: gateService.summary, enabled });
}

export function useGateUnits(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "units"], queryFn: gateService.units, enabled, staleTime: 5 * 60_000 });
}

export function useGateUnit(enabled: boolean, id: string | null) {
  return useQuery({ queryKey: [...clave, "unit", id], queryFn: () => gateService.unit(id!), enabled: enabled && Boolean(id) });
}

export function useGateInside(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "inside"], queryFn: gateService.inside, enabled });
}

export function useGateLog(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "log"], queryFn: gateService.log, enabled });
}

/** Tras registrar o deshacer, el resumen y la bitácora se vuelven a pedir. */
export function useGateRefresh() {
  const qc = useQueryClient();
  return () => {
    void qc.invalidateQueries({ queryKey: [...clave, "summary"] });
    void qc.invalidateQueries({ queryKey: [...clave, "log"] });
    void qc.invalidateQueries({ queryKey: [...clave, "unit"] });
    void qc.invalidateQueries({ queryKey: [...clave, "inside"] });
  };
}

export function useGateUndo() {
  const refresh = useGateRefresh();
  return useMutation({ mutationFn: gateService.undo, onSettled: refresh });
}
