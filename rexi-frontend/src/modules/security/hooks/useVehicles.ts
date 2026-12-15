import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { complexVehicleService, myVehicleService } from "../services/vehicleService";
import type { UpdateVehicleInput, VehicleDecision, VehicleListParams } from "../types";

const mine = ["me", "vehicles"] as const;

export function useMyVehicles(enabled: boolean) {
  return useQuery({ queryKey: mine, queryFn: myVehicleService.list, enabled });
}

export function useRegisterVehicle() {
  const qc = useQueryClient();
  return useMutation({ mutationFn: myVehicleService.register, onSuccess: () => qc.invalidateQueries({ queryKey: mine }) });
}

export function useUpdateVehicle(id: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (input: UpdateVehicleInput) => myVehicleService.update(id, input),
    onSuccess: () => qc.invalidateQueries({ queryKey: mine }),
  });
}

/** Retirar (por aprobar, se borra) o dar de baja (aprobado, queda en el historial). */
export function useRemoveVehicle() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ id, pending }: { id: string; pending: boolean }) => (pending ? myVehicleService.withdraw(id) : myVehicleService.deactivate(id).then(() => undefined)),
    onSuccess: () => qc.invalidateQueries({ queryKey: mine }),
  });
}

const deComplejo = (complexId: string | null) => ["vehicles", complexId] as const;

export function useComplexVehicles(complexId: string | null, params: VehicleListParams) {
  return useQuery({
    queryKey: [...deComplejo(complexId), "list", params],
    queryFn: () => complexVehicleService.list(complexId!, params),
    enabled: Boolean(complexId),
    placeholderData: (prev) => prev,
  });
}

export function useComplexVehicle(complexId: string | null, id: string | null) {
  return useQuery({ queryKey: [...deComplejo(complexId), "detail", id], queryFn: () => complexVehicleService.get(complexId!, id!), enabled: Boolean(complexId && id) });
}

export function useVehicleCard(complexId: string | null, id: string | null) {
  return useQuery({
    queryKey: [...deComplejo(complexId), "card", id],
    queryFn: () => complexVehicleService.card(complexId!, id!),
    enabled: Boolean(complexId && id),
    staleTime: Infinity,
    retry: false,
  });
}

/** Aprobar, rechazar, deshacer o dar de baja. El detalle queda con la respuesta y la lista se vuelve a pedir. */
export function useDecideVehicle(complexId: string | null, id: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ decision, reason }: { decision: VehicleDecision; reason?: string }) => complexVehicleService.decide(complexId!, id!, decision, reason),
    onSuccess: (d) => {
      qc.setQueryData([...deComplejo(complexId), "detail", id], d);
      void qc.invalidateQueries({ queryKey: [...deComplejo(complexId), "list"] });
    },
  });
}

export function useApproveBatch(complexId: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (ids: string[]) => complexVehicleService.approveBatch(complexId!, ids),
    onSettled: () => qc.invalidateQueries({ queryKey: deComplejo(complexId) }),
  });
}

/** Deshacer el lote: cada vehículo aprobado vuelve a por aprobar (dentro del minuto). */
export function useUndoBatch(complexId: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (ids: string[]) => Promise.all(ids.map((id) => complexVehicleService.decide(complexId!, id, "undo"))),
    onSettled: () => qc.invalidateQueries({ queryKey: deComplejo(complexId) }),
  });
}
