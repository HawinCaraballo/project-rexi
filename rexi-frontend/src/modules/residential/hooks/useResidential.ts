"use client";

import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useAuthStore } from "@/store/authStore";
import { useComplexStore } from "@/store/complexStore";
import { residentialService } from "../services/residentialService";
import type { ComplexInput, CreateUnitInput, UnitInput } from "../types";

export const residentialKeys = {
  complexes: ["complexes"] as const,
  complex: (id: string) => ["complexes", id] as const,
  structure: (id: string, towerId: string | undefined, page: number) => ["complexes", id, "structure", towerId ?? "todas", page] as const,
  unit: (id: string) => ["units", id] as const,
};

export function useMyComplexes(enabled = true) {
  return useQuery({ queryKey: residentialKeys.complexes, queryFn: residentialService.listComplexes, enabled });
}

/**
 * Conjunto activo: el que eligió en «Mis conjuntos»; si no eligió, el de su perfil; si no, el primero que administra.
 * Devuelve null mientras no hay ninguno (conjunto nuevo sin crear).
 */
export function useActiveComplexId(enabled = true): { id: string | null; loading: boolean } {
  const active = useComplexStore((s) => s.activeComplexId);
  const profile = useAuthStore((s) => s.user?.complexId ?? null);
  const list = useMyComplexes(enabled);
  const ids = list.data?.map((c) => c.id) ?? [];
  if (list.isPending) return { id: null, loading: true };
  const id = [active, profile].find((x) => x && ids.includes(x)) ?? ids[0] ?? null;
  return { id, loading: false };
}

export function useComplex(id: string | null) {
  return useQuery({ queryKey: residentialKeys.complex(id ?? ""), queryFn: () => residentialService.getComplex(id!), enabled: Boolean(id) });
}

export function useStructure(id: string | null, towerId: string | undefined, page: number, pageSize = 20) {
  return useQuery({
    queryKey: residentialKeys.structure(id ?? "", towerId, page),
    queryFn: () => residentialService.getStructure(id!, { towerId, page, pageSize }),
    enabled: Boolean(id),
    placeholderData: keepPreviousData,
  });
}

export function useUnit(id: string | null) {
  return useQuery({ queryKey: residentialKeys.unit(id ?? ""), queryFn: () => residentialService.getUnit(id!), enabled: Boolean(id), retry: false });
}

function useInvalidateResidential() {
  const qc = useQueryClient();
  return () => qc.invalidateQueries({ queryKey: residentialKeys.complexes });
}

export function useCreateComplex() {
  const invalidate = useInvalidateResidential();
  const setActive = useComplexStore((s) => s.setActiveComplex);
  return useMutation({
    mutationFn: (body: ComplexInput) => residentialService.createComplex(body),
    onSuccess: (c) => {
      setActive(c.id);
      return invalidate();
    },
  });
}

export function useUpdateComplex(id: string) {
  const invalidate = useInvalidateResidential();
  return useMutation({ mutationFn: (body: ComplexInput) => residentialService.updateComplex(id, body), onSuccess: () => invalidate() });
}

export function useSaveUnit(complexId: string, unitId?: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateUnitInput | UnitInput) =>
      unitId ? residentialService.updateUnit(unitId, body) : residentialService.createUnit(complexId, body as CreateUnitInput),
    onSuccess: () => Promise.all([qc.invalidateQueries({ queryKey: residentialKeys.complexes }), qc.invalidateQueries({ queryKey: ["units"] })]),
  });
}
