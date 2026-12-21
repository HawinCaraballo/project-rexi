import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { documentService, myDocumentService } from "../services/documentService";

const clave = ["documents"] as const;

function useRefresh() {
  const qc = useQueryClient();
  return () => void qc.invalidateQueries({ queryKey: clave });
}

export function useDocuments(complexId: string | null) {
  return useQuery({ queryKey: [...clave, "list", complexId], queryFn: () => documentService.list(complexId!), enabled: Boolean(complexId) });
}

export function useDocument(complexId: string | null, id: string | null) {
  return useQuery({ queryKey: [...clave, "one", complexId, id], queryFn: () => documentService.one(complexId!, id!), enabled: Boolean(complexId && id) });
}

export function useUploadDocument(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (form: FormData) => documentService.upload(complexId!, form), onSuccess: refresh });
}

export function useAddVersion(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (v: { id: string; form: FormData }) => documentService.addVersion(complexId!, v.id, v.form), onSuccess: refresh });
}

export function useRetireDocument(complexId: string | null) {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (id: string) => documentService.retire(complexId!, id), onSuccess: refresh });
}

export function useMyDocuments(enabled: boolean) {
  return useQuery({ queryKey: [...clave, "mine"], queryFn: myDocumentService.list, enabled });
}
