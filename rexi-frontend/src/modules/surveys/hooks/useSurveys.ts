import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { complexSurveyService, mySurveyService } from "../services/surveyService";
import type { NewSurvey } from "../types";

const clave = ["surveys"] as const;

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useComplexSurveys(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "admin", complexId], queryFn: () => complexSurveyService.list(complexId!), enabled: Boolean(complexId) });
}

export function useSurvey(complexId: string | null, id: string | null) {
  return useQuery({ queryKey: [...clave, "admin-one", complexId, id], queryFn: () => complexSurveyService.get(complexId!, id!), enabled: Boolean(complexId && id) });
}

export function useCreateSurvey(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (body: NewSurvey) => complexSurveyService.create(complexId!, body), onSuccess: refresh });
}

export function useEndSurvey(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id: string; reason?: string }) =>
      v.reason === undefined ? complexSurveyService.close(complexId!, v.id) : complexSurveyService.cancel(complexId!, v.id, v.reason),
    onSuccess: refresh,
  });
}

export function useMySurveys(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "mine"], queryFn: mySurveyService.list, enabled });
}

export function useVoteSurvey() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (v: { id: string; optionId: string; unitId?: string }) => mySurveyService.vote(v.id, v.optionId, v.unitId), onSuccess: refresh });
}
