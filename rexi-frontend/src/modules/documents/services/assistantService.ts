import { apiClient } from "@/services/api";
import type { AssistantReply, AssistantStatus, UnansweredQuestions } from "../types";

/** Bot del reglamento. Cada función es un endpoint del backend. */
export const assistantService = {
  status: () => apiClient.get<AssistantStatus>("/me/assistant").then((r) => r.data),
  /** 429 con `resetsAt` al pasar el límite del día; 503 si la IA no responde. */
  ask: (body: { question: string; complexId?: string }) => apiClient.post<AssistantReply>("/me/assistant/questions", body).then((r) => r.data),
  /** Administradora: lo que los documentos no responden, sin decir quién preguntó. */
  unanswered: (complexId: string) => apiClient.get<UnansweredQuestions>(`/complexes/${complexId}/assistant/unanswered`).then((r) => r.data),
};
