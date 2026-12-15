import { apiClient } from "@/services/api";
import type {
  ChangeRuleInput,
  ComplexRules,
  RuleChangeRow,
  RuleState,
} from "../types";

export const ruleService = {
  list: (complexId: string) =>
    apiClient
      .get<ComplexRules>(`/complexes/${complexId}/rules`)
      .then((r) => r.data),
  change: (complexId: string, ruleId: string, input: ChangeRuleInput) =>
    apiClient
      .patch<RuleState>(`/complexes/${complexId}/rules/${ruleId}`, input)
      .then((r) => r.data),
  history: (complexId: string) =>
    apiClient
      .get<RuleChangeRow[]>(`/complexes/${complexId}/rules/history`)
      .then((r) => r.data),
};
