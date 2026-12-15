import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { myVehicleService } from "../services/vehicleService";

const mine = ["me", "vehicles"] as const;

export function useMyVehicles(enabled: boolean) {
  return useQuery({ queryKey: mine, queryFn: myVehicleService.list, enabled });
}

export function useRegisterVehicle() {
  const qc = useQueryClient();
  return useMutation({ mutationFn: myVehicleService.register, onSuccess: () => qc.invalidateQueries({ queryKey: mine }) });
}

/** Retirar (por aprobar, se borra) o dar de baja (aprobado, queda en el historial). */
export function useRemoveVehicle() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ id, pending }: { id: string; pending: boolean }) => (pending ? myVehicleService.withdraw(id) : myVehicleService.deactivate(id).then(() => undefined)),
    onSuccess: () => qc.invalidateQueries({ queryKey: mine }),
  });
}
