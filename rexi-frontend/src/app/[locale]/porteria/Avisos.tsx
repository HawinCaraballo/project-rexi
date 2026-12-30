"use client";

import { useTranslations } from "next-intl";
import { Panel } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Estado } from "@/components/ui/Estado";
import { USE_DEMO_DATA } from "@/lib/constants";
import { horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useGateAlerts, useGateRefresh } from "@/modules/gate/hooks/useGate";
import { useCaseta } from "@/modules/gate/offline/caseta";
import { useGateRealtime } from "@/modules/gate/hooks/useGateRealtime";
import type { GateAlert } from "@/modules/gate/types";

/** Avisos de portería en tiempo real (openspec/changes/centro-notificaciones, 5.1). La demo no los tiene: dependen de la API. */
export function Avisos() {
  return USE_DEMO_DATA ? null : <AvisosApi />;
}

function AvisosApi() {
  const t = useTranslations("avisosPorteria");
  const listo = useRequireSession();
  const sinConexion = useCaseta((s) => s.sinConexion);
  const refrescar = useGateRefresh();
  const enVivo = useGateRealtime(listo && !sinConexion, refrescar);
  const q = useGateAlerts(listo, enVivo === true);
  // Lo que se registra sin conexión no cambia estos avisos: mostrarían «Por llegar» a quien ya entró.
  if (sinConexion) return null;
  return (
    <Panel title={t("title")}>
      {enVivo === false && <Banner tone="warning" live>{t("offline")}</Banner>}
      {q.isError && !q.data && <Banner tone="error">{t("loadError")}</Banner>}
      {/* El lector de pantalla anuncia lo que llega sin recargar. */}
      <div aria-live="polite">
        {!q.data ? (
          !q.isError && <p className="type-body text-text-secondary">{t("loading")}</p>
        ) : q.data.length === 0 ? (
          <p className="type-body text-text-secondary">{t("empty")}</p>
        ) : (
          <ul className="flex flex-col">
            {q.data.map((a) => (
              <Aviso key={a.id} aviso={a} />
            ))}
          </ul>
        )}
      </div>
      <Button size="sm" variant="secondary" className="self-start" loading={q.isFetching && !q.isPending} onClick={() => void q.refetch()}>
        {t("refresh")}
      </Button>
    </Panel>
  );
}

function Aviso({ aviso: a }: { aviso: GateAlert }) {
  const t = useTranslations("avisosPorteria");
  const visita = a.kind === "visit";
  const datos = [a.unit && t("unit", { unidad: a.unit }), a.plate && t("plate", { placa: a.plate }), visita ? t("arrives", { hora: horaCorta(a.at) }) : horaCorta(a.at)].filter(Boolean);
  return (
    <li className="flex flex-wrap items-start justify-between gap-x-4 gap-y-2 border-b-2 border-divider py-3 first:pt-0 last:border-0 last:pb-0">
      <div className="flex min-w-0 flex-col gap-1">
        <span className="type-body font-semibold">{a.text}</span>
        <span className="type-body-sm text-text-secondary">{datos.join(" | ")}</span>
      </div>
      <Estado tono={visita ? "espera" : "problema"}>{t(a.kind)}</Estado>
    </li>
  );
}
