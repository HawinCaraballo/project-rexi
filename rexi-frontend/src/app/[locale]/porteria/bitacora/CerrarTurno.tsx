"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Dialog } from "@/components/ui/Dialog";
import { useCerrarSesion } from "@/modules/auth/hooks/useCerrarSesion";
import { ResumenEntrega } from "@/modules/gate/components/ResumenEntrega";
import { useCaseta } from "@/modules/gate/offline/caseta";
import { useCloseShift, useShift } from "@/modules/gate/hooks/useShift";

/** «Cerrar turno» (E09 › CU-1.09.10): muestra el resumen que recibe el que entra, cierra el turno y la sesión. */
export function CerrarTurno() {
  const t = useTranslations("turnos");
  const tc = useTranslations("caseta");
  const sinConexion = useCaseta((s) => s.sinConexion);
  const { data, refetch, isFetching, isError } = useShift();
  const [abierto, setAbierto] = useState(false);
  const cerrar = useCloseShift();
  const salir = useCerrarSesion(true);
  if (!data?.current) return null;
  const id = data.current.id;

  return (
    <>
      <ActionBar note={t("closeNote")}>
        <Button
          onClick={() => {
            // Las cifras de cuando se abrió la pantalla pueden haber cambiado.
            void refetch();
            setAbierto(true);
          }}
        >
          {t("close")}
        </Button>
      </ActionBar>
      <Dialog
        open={abierto}
        onOpenChange={setAbierto}
        title={t("closeTitle")}
        description={t("closeDescription")}
        footer={
          <>
            {/* Cerrar dos veces no cambia nada: si falla la salida, se puede repetir completo. */}
            <Button disabled={sinConexion} loading={cerrar.isPending || salir.isPending} onClick={() => cerrar.mutate(id, { onSuccess: () => salir.mutate("?cerrado=1") })}>{t("close")}</Button>
            <Button variant="ghost" onClick={() => setAbierto(false)}>{t("stay")}</Button>
          </>
        }
      >
        {sinConexion && <Banner tone="warning">{tc("closeNeedsNet")}</Banner>}
        {cerrar.isError && <Banner tone="error">{t("closeFailed")}</Banner>}
        {salir.isError && <Banner tone="error">{t("closedNotOut")}</Banner>}
        {isFetching ? <p role="status" className="type-body text-text-secondary">{t("loading")}</p> : isError ? <Banner tone="warning">{t("handoverFailed")}</Banner> : <ResumenEntrega datos={data.handover} />}
      </Dialog>
    </>
  );
}
