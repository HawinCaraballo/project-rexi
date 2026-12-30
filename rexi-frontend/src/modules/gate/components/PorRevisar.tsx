"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { useStaffComplex } from "@/modules/staff/hooks/useStaff";
import { offlineService } from "../services/offlineService";

const A_LA_VEZ = 3;

/** CU-1.09.12: lo que la caseta registró sin conexión y chocó al subir. «Marcar revisado» no lo borra de la bitácora. */
export function PorRevisar() {
  const t = useTranslations("caseta");
  const complexId = useStaffComplex();
  const qc = useQueryClient();
  const clave = ["gate", "reviews", complexId];
  const q = useQuery({ queryKey: clave, queryFn: () => offlineService.reviews(complexId!), enabled: Boolean(complexId), staleTime: 0 });
  const [listo, setListo] = useState(false);
  const marcar = useMutation({
    mutationFn: (id: string) => offlineService.markReviewed(complexId!, id),
    onSuccess: () => {
      setListo(true);
      void qc.invalidateQueries({ queryKey: clave });
    },
  });
  const filas = q.data ?? [];
  return (
    <>
      <p role="status" className="flex items-start gap-2 type-body empty:hidden">
        {listo && (
          <>
            <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
            {t("reviewed")}
          </>
        )}
      </p>
      {marcar.isError && <Banner tone="error">{t("reviewFailed")}</Banner>}
      {filas.slice(0, A_LA_VEZ).map((r) => (
        <Banner
          key={r.id}
          tone="warning"
          action={
            <Button size="sm" variant="secondary" loading={marcar.isPending && marcar.variables === r.id} onClick={() => marcar.mutate(r.id)}>
              {t("markReviewed")}
            </Button>
          }
        >
          {t("reviewIntro")} {t(r.unit ? "reviewLine" : "reviewLineNoUnit", { when: `${fechaCorta(r.at)}, ${horaCorta(r.at)}`, who: r.who, unit: r.unit, reason: r.review })}
        </Banner>
      ))}
      {filas.length > A_LA_VEZ && <p className="type-body-sm text-text-secondary">{t("reviewMore", { count: filas.length - A_LA_VEZ })}</p>}
    </>
  );
}
