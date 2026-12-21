"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { ReportarNovedad } from "@/modules/incidents/components/ReportarNovedad";
import { EstadoNovedad } from "@/modules/incidents/Estados";
import { useMyIncidents } from "@/modules/incidents/hooks/useIncidents";
import type { MyIncident } from "@/modules/incidents/types";

/** Novedades del residente (openspec/changes/reportes-novedades-ia): reportar y ver cómo van. */
export function MisNovedades() {
  const t = useTranslations("novedades");
  const listo = useRequireSession();
  const q = useMyIncidents(listo);
  const [abierta, setAbierta] = useState<string | null>(null);
  const [nueva, setNueva] = useState(false);
  const [aviso, setAviso] = useState("");
  const x = q.data?.find((n) => n.id === abierta) ?? null;

  const columnas: Column<MyIncident>[] = [
    { key: "codigo", header: t("cols.code"), emphasis: true, render: (r) => r.code },
    { key: "lugar", header: t("cols.location"), mobile: "title", render: (r) => r.location },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (r) => <EstadoNovedad status={r.status} /> },
    { key: "fecha", header: t("cols.created"), render: (r) => fechaCorta(r.createdAt) },
  ];

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );

  return (
    <>
      <Banner tone="warning">{t("form.danger")}</Banner>
      {aviso && <p role="status" className="type-body">{aviso}</p>}
      <div>
        <Button onClick={() => { setAviso(""); setNueva(true); }}>{t("mine.new")}</Button>
      </div>
      <DataTable
        caption={t("mine.title")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(r) => r.id}
        loading={!q.data}
        actions={(r) => (
          <Button size="sm" variant="ghost" onClick={() => setAbierta(r.id)}>
            {t("open")} <span className="sr-only">{r.code}</span>
          </Button>
        )}
        empty={<EmptyState title={t("mine.emptyTitle")} description={t("mine.emptyDescription")} />}
      />
      {nueva && <ReportarNovedad from="resident" onClose={() => setNueva(false)} onSent={() => setAviso(t("mine.sent"))} />}
      {x && (
        <Dialog
          open
          onOpenChange={(o) => !o && setAbierta(null)}
          title={`${x.code} | ${x.location}`}
          description={fechaConAnio(x.createdAt)}
          footer={<Button variant="ghost" onClick={() => setAbierta(null)}>{t("close")}</Button>}
        >
          <div className="flex flex-col gap-3">
            <p><EstadoNovedad status={x.status} /></p>
            <p className="type-body">{x.description}</p>
            {x.lastNote && (
              <p className="type-body-sm text-text-secondary">
                <span className="font-semibold">{t("mine.lastNote")}</span> {x.lastNote}
              </p>
            )}
          </div>
        </Dialog>
      )}
    </>
  );
}
