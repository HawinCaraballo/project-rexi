import { apiClient } from "@/services/api";
import type { LateInterest, SaveLateInterestInput } from "../types";

export const lateInterestService = {
  get: (complexId: string) => apiClient.get<LateInterest>(`/complexes/${complexId}/late-interest`).then((r) => r.data),
  save: (complexId: string, input: SaveLateInterestInput) => apiClient.put<LateInterest>(`/complexes/${complexId}/late-interest`, input).then((r) => r.data),
};
