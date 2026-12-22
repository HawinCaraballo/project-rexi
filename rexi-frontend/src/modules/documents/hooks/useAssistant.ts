import { useMutation, useQuery } from "@tanstack/react-query";
import { assistantService } from "../services/assistantService";

const clave = ["assistant"] as const;

export function useAssistantStatus(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "status"], queryFn: assistantService.status, enabled, staleTime: 0 });
}

export function useAskAssistant() {
  return useMutation({ mutationFn: assistantService.ask });
}

export function useUnansweredQuestions(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "unanswered", complexId], queryFn: () => assistantService.unanswered(complexId!), enabled: Boolean(complexId) });
}
