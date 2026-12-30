import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useCaseta } from "../offline/caseta";
import { refrescarLista } from "../offline/sincronizar";
import { gateService } from "../services/gateService";

const clave = ["gate"] as const;

export function useGateSummary(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "summary"], queryFn: gateService.summary, enabled });
}

/** Urgencias y visitas por llegar. Con tiempo real basta revisar de vez en cuando (una visita entra en la lista al acercarse su hora); sin él, cada minuto. */
export function useGateAlerts(enabled: boolean, enVivo: boolean) {
  return useQuery({ queryKey: [...clave, "alerts"], queryFn: gateService.alerts, enabled, refetchInterval: enVivo ? 5 * 60_000 : 60_000 });
}

/** Sin conexión, las de la lista descargada. */
export function useGateUnits(enabled: boolean) {
  const guardadas = useCaseta((s) => (s.sinConexion ? s.lista?.units : undefined));
  const q = useQuery({ queryKey: [...clave, "units"], queryFn: gateService.units, enabled: enabled && !guardadas, staleTime: 5 * 60_000 });
  return { data: guardadas ?? q.data };
}

export function useGateUnit(enabled: boolean, id: string | null) {
  return useQuery({ queryKey: [...clave, "unit", id], queryFn: () => gateService.unit(id!), enabled: enabled && Boolean(id) });
}

export function useGateInside(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "inside"], queryFn: gateService.inside, enabled });
}

export function useGateLog(enabled: boolean, turno = false) {
  return useQuery({ queryKey: [...clave, "log", turno ? "turno" : "hoy"], queryFn: () => gateService.log(turno), enabled });
}

/** Tras registrar o deshacer, el resumen y la bitácora se vuelven a pedir. */
export function useGateRefresh() {
  const qc = useQueryClient();
  return () => {
    void qc.invalidateQueries({ queryKey: [...clave, "summary"] });
    void qc.invalidateQueries({ queryKey: [...clave, "log"] });
    void qc.invalidateQueries({ queryKey: [...clave, "unit"] });
    void qc.invalidateQueries({ queryKey: [...clave, "inside"] });
    void qc.invalidateQueries({ queryKey: [...clave, "alerts"] });
    // La lista de la caseta también dice quién está adentro.
    refrescarLista();
  };
}

export function useGateUndo() {
  const refresh = useGateRefresh();
  return useMutation({ mutationFn: gateService.undo, onSettled: refresh });
}
