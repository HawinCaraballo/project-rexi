import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { staffService } from "../services/staffService";
import type { NewStaff, StaffSecret } from "../types";

const clave = ["staff"] as const;

/** Conjunto en el que se está trabajando. En la demo, uno fijo. */
export function useStaffComplex(): string | null {
  const listo = useRequireSession();
  const { id } = useActiveComplexId(!USE_DEMO_DATA && listo);
  return USE_DEMO_DATA ? "demo" : listo ? id : null;
}

export function useStaff(complexId: string | null, enabled = true) {
  return useQuery({ queryKey: [...clave, complexId], queryFn: () => staffService.list(complexId!), enabled: Boolean(complexId) && enabled });
}

function useCambio<V, R>(fn: (v: V) => Promise<R>) {
  const qc = useQueryClient();
  // `gcTime: 0`: la respuesta puede traer una contraseña temporal; no se queda en memoria al salir de la pantalla.
  return useMutation({ mutationFn: fn, gcTime: 0, onSuccess: () => void qc.invalidateQueries({ queryKey: clave }) });
}

export const useCreateStaff = (complexId: string | null) => useCambio((v: NewStaff) => staffService.create(complexId!, v));
export const useResetStaff = (complexId: string | null) => useCambio((v: { id: string; secret: StaffSecret }) => staffService.reset(complexId!, v.id, v.secret));
export const useSetStaffActive = (complexId: string | null) => useCambio((v: { id: string; active: boolean }) => staffService.setActive(complexId!, v.id, v.active));
