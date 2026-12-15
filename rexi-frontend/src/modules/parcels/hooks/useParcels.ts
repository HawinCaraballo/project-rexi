import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { parcelService } from "../services/parcelService";
import type { ParcelView } from "../types";

const clave = ["parcels"] as const;

export function useParcels(enabled: boolean, view: ParcelView) {
  return useQuery({
    queryKey: [...clave, "list", view],
    queryFn: () => parcelService.list(view),
    enabled,
  });
}

export function useParcelUnit(unitId: string | null) {
  return useQuery({
    queryKey: [...clave, "unit", unitId],
    queryFn: () => parcelService.unit(unitId!),
    enabled: Boolean(unitId),
    staleTime: 0,
  });
}

export function useMyParcels(enabled: boolean, unitId?: string | null) {
  return useQuery({
    queryKey: [...clave, "mine", unitId ?? null],
    queryFn: () => parcelService.mine(unitId),
    enabled,
  });
}

/** Tras registrar, entregar, asignar o deshacer: las listas, el diálogo y el resumen de portería. */
function useRefresh() {
  const qc = useQueryClient();
  return () => {
    void qc.invalidateQueries({ queryKey: clave });
    void qc.invalidateQueries({ queryKey: ["gate", "summary"] });
    void qc.invalidateQueries({ queryKey: ["gate", "log"] });
  };
}

export function useRegisterParcel() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: parcelService.register,
    onSuccess: refresh,
  });
}

export function useAssignParcel() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: ({ id, unitId }: { id: string; unitId: string }) =>
      parcelService.assign(id, unitId),
    onSuccess: refresh,
  });
}

export function useDeliverParcels() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: parcelService.deliver, onSettled: refresh });
}

export function useUndoDelivery() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: parcelService.undo, onSettled: refresh });
}
