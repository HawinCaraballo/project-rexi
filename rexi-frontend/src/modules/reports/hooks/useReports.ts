import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { reportService } from "../services/reportService";

export function useAssemblyReport(
  complexId: string | null,
  from: string,
  to: string,
  enabled: boolean,
) {
  return useQuery({
    queryKey: ["reports", "assembly", complexId, from, to],
    queryFn: () => reportService.assembly(complexId!, from, to),
    enabled: Boolean(complexId) && enabled,
    placeholderData: keepPreviousData,
  });
}
