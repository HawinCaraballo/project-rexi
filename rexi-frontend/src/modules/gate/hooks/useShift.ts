import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";
import { shiftService } from "../services/shiftService";
import type { GateShiftStatus } from "../types";

/** Por persona: en un equipo compartido, quien ingresa no hereda el turno de la sesión anterior. */
const claveTurno = (userId?: string) => ["gate", "shift", userId] as const;

/** El turno de quien ingresó y cómo está la portería. Solo portería y con la API. */
export function useShift() {
  const user = useAuthStore((s) => s.user);
  return useQuery({ queryKey: claveTurno(user?.id), queryFn: shiftService.status, enabled: !USE_DEMO_DATA && user?.role === "Guard" });
}

export function useStartShift() {
  const qc = useQueryClient();
  const userId = useAuthStore((s) => s.user?.id);
  return useMutation({
    mutationFn: shiftService.start,
    onSuccess: (current) => {
      qc.setQueryData<GateShiftStatus>(claveTurno(userId), (s) => s && { ...s, current, previousGuard: null });
      void qc.invalidateQueries({ queryKey: ["gate", "log"] });
    },
  });
}

/** Sin refrescar el turno al terminar: enseguida se cierra la sesión. */
export const useCloseShift = () => useMutation({ mutationFn: shiftService.close });

/** Turnos del conjunto. Siempre se vuelven a pedir: cambian desde la caseta y al restablecer un acceso. */
export function useShifts(complexId: string | null, page: number, pageSize: number, enabled = true) {
  return useQuery({
    queryKey: ["gate", "shifts", complexId, page, pageSize],
    queryFn: () => shiftService.list(complexId!, page, pageSize),
    enabled: Boolean(complexId) && enabled,
    placeholderData: keepPreviousData,
    staleTime: 0,
  });
}
