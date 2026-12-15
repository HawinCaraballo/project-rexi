import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { residentService } from "../services/residentService";
import type { CreateOwnerInput, ResidentListParams } from "../residents";

const clave = (complexId: string | null) => ["residents", complexId] as const;

export function useResidents(complexId: string | null, params: ResidentListParams) {
  return useQuery({
    queryKey: [...clave(complexId), "list", params],
    queryFn: () => residentService.list(complexId!, params),
    enabled: Boolean(complexId),
    placeholderData: (prev) => prev,
  });
}

export function useResidentUnits(complexId: string | null) {
  return useQuery({ queryKey: [...clave(complexId), "units"], queryFn: () => residentService.units(complexId!), enabled: Boolean(complexId) });
}

export function useResident(complexId: string | null, id: string) {
  return useQuery({ queryKey: [...clave(complexId), "detail", id], queryFn: () => residentService.get(complexId!, id), enabled: Boolean(complexId && id) });
}

export function useCreateOwner(complexId: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (input: CreateOwnerInput) => residentService.create(complexId!, input),
    onSuccess: () => qc.invalidateQueries({ queryKey: clave(complexId) }),
  });
}

/** CU-1.06.10: «Revocar acceso» de un arrendatario. */
export function useRevoke(complexId: string | null, id: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: () => residentService.revoke(complexId!, id),
    onSuccess: () => qc.invalidateQueries({ queryKey: clave(complexId) }),
  });
}

/** Reenviar la invitación o, con `email`, corregir el correo (o invitar a quien no tenía). */
export function useInvite(complexId: string | null, id: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (email?: string) => (email === undefined ? residentService.resend(complexId!, id) : residentService.changeEmail(complexId!, id, email)),
    onSuccess: () => qc.invalidateQueries({ queryKey: clave(complexId) }),
  });
}
