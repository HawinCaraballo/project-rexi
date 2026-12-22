import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { lateInterestService } from "../services/lateInterestService";
import type { SaveLateInterestInput } from "../types";

export function useLateInterest(complexId: string | null) {
  return useQuery({
    queryKey: ["late-interest", complexId],
    queryFn: () => lateInterestService.get(complexId!),
    enabled: Boolean(complexId),
  });
}

export function useSaveLateInterest(complexId: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (input: SaveLateInterestInput) => lateInterestService.save(complexId!, input),
    onSuccess: (data) => {
      qc.setQueryData(["late-interest", complexId], data);
      // El cambio queda en el historial de reglas y cambia la vista previa de las cuotas.
      return Promise.all([qc.invalidateQueries({ queryKey: ["rules", complexId] }), qc.invalidateQueries({ queryKey: ["fees"] })]);
    },
  });
}
