import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ruleService } from "../services/ruleService";
import type { ChangeRuleInput } from "../types";

const clave = ["rules"] as const;

export function useComplexRules(complexId: string | null) {
  return useQuery({
    queryKey: [...clave, complexId],
    queryFn: () => ruleService.list(complexId!),
    enabled: Boolean(complexId),
  });
}

export function useRuleHistory(complexId: string | null) {
  return useQuery({
    queryKey: [...clave, complexId, "history"],
    queryFn: () => ruleService.history(complexId!),
    enabled: Boolean(complexId),
  });
}

export function useChangeRule(complexId: string | null) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ id, input }: { id: string; input: ChangeRuleInput }) =>
      ruleService.change(complexId!, id, input),
    onSettled: () => qc.invalidateQueries({ queryKey: [...clave, complexId] }),
  });
}
