"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Select, TextArea } from "@/components/ui/Field";
import { Pagination } from "@/components/ui/Pagination";
import { useAviso, type Avisar } from "@/components/ui/useAviso";
import { isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { EstadoNovedad, PrioridadNovedad } from "@/modules/incidents/Estados";
import { useIncident, useIncidentAction, useIncidents, useUndoIncident } from "@/modules/incidents/hooks/useIncidents";
import { incidentService } from "@/modules/incidents/services/incidentService";
import type { IncidentPriority, IncidentRow, IncidentStatus } from "@/modules/incidents/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";

const PAGE = 20;
const ESTADOS: IncidentStatus[] = ["new", "inReview", "attended", "discarded"];
const PRIORIDADES: IncidentPriority[] = ["urgent", "high", "medium", "low"];

/** Un 409 trae su título y el siguiente paso listos para mostrar. */
function mensaje(e: unknown, fallback: string) {
  return isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(" ") : fallback;
}

/** A9 Novedades (openspec/changes/reportes-novedades-ia; *Supuesto* hasta que el CEO apruebe el alcance): bandeja por prioridad. */
export function Novedades() {
  const t = useTranslations("novedades");
  const listo = useRequireSession();
  const { id } = useActiveComplexId();
  const complexId = listo ? id : null;
  const [estado, setEstado] = useState<IncidentStatus | "">("");
  const [pagina, setPagina] = useState(1);
  const [abierta, setAbierta] = useState<string | null>(null);
  const { avisar, aviso } = useAviso();
  const q = useIncidents(complexId, estado || undefined, pagina, PAGE);

  const columnas: Column<IncidentRow>[] = [
    { key: "codigo", header: t("cols.code"), emphasis: true, render: (r) => r.code },
    { key: "lugar", header: t("cols.location"), mobile: "title", render: (r) => r.location },
    { key: "prioridad", header: t("cols.priority"), mobile: "status", render: (r) => <PrioridadNovedad priority={r.priority} /> },
    { key: "estado", header: t("cols.status"), render: (r) => <EstadoNovedad status={r.status} /> },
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
      <div className="flex flex-wrap items-end gap-3">
        <Select label={t("filters.status")} value={estado} onChange={(e) => { setEstado(e.target.value as IncidentStatus | ""); setPagina(1); }}>
          <option value="">{t("filters.all")}</option>
          {ESTADOS.map((s) => (
            <option key={s} value={s}>{t(`status.${s}`)}</option>
          ))}
        </Select>
      </div>
      <DataTable
        caption={t("title")}
        columns={columnas}
        rows={q.data?.items ?? []}
        rowKey={(r) => r.id}
        loading={!q.data}
        actions={(r) => (
          <Button size="sm" variant="ghost" onClick={() => setAbierta(r.id)}>
            {t("open")} <span className="sr-only">{r.code}</span>
          </Button>
        )}
        empty={<EmptyState title={t("emptyTitle")} description={t("emptyDescription")} />}
      />
      <Pagination page={pagina} pageSize={PAGE} total={q.data?.total ?? 0} onChange={setPagina} label={t("pages")} />
      <Detalle complexId={complexId} id={abierta} onClose={() => setAbierta(null)} avisar={avisar} />
      {aviso}
    </>
  );
}

function Detalle({ complexId, id, onClose, avisar }: { complexId: string | null; id: string | null; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("novedades");
  const q = useIncident(complexId, id);
  const accion = useIncidentAction(complexId);
  const deshacer = useUndoIncident(complexId);
  const [nota, setNota] = useState("");
  const [error, setError] = useState("");
  const [guardado, setGuardado] = useState("");
  const d = q.data;
  const i = d?.incident;
  const abierta = i && i.status !== "attended" && i.status !== "discarded";

  function cerrar() {
    setNota("");
    setError("");
    setGuardado("");
    onClose();
  }

  function ejecutar(v: Parameters<typeof accion.mutate>[0]) {
    setError("");
    setGuardado("");
    accion.mutate(v, {
      onSuccess: () => {
        // La prioridad y la nota no cierran el detalle: se confirman ahí mismo. Un cambio de estado cierra y se puede deshacer.
        if (v.kind === "priority") return setGuardado(t("done.priority"));
        if (v.kind === "note") {
          setNota("");
          return setGuardado(t("done.note"));
        }
        cerrar();
        avisar(t(`done.${v.status as "inReview" | "attended" | "discarded"}`), () => deshacer.mutateAsync(v.id));
      },
      onError: (e) => setError(mensaje(e, t("failed"))),
    });
  }

  async function verFoto() {
    window.open(await incidentService.photo(complexId!, id!), "_blank", "noopener");
  }

  return (
    <Dialog
      open={id !== null}
      onOpenChange={(o) => !o && cerrar()}
      title={i ? `${i.code} | ${i.location}` : t("title")}
      description={i ? `${i.reportedBy} | ${fechaConAnio(i.createdAt)}` : undefined}
      footer={
        <>
          {abierta && <Button loading={accion.isPending} onClick={() => ejecutar({ id: id!, kind: "status", status: "attended", note: nota.trim() || undefined })}>{t("actions.attend")}</Button>}
          <Button variant="ghost" onClick={cerrar}>{t("close")}</Button>
        </>
      }
    >
      {q.isError ? (
        <Banner tone="error">{t("loadError")}</Banner>
      ) : !d || !i ? null : (
        <div className="flex flex-col gap-4">
          {error && <Banner tone="error">{error}</Banner>}
          <p role="status" className="type-body empty:hidden">{guardado}</p>
          <p className="flex flex-wrap items-center gap-2">
            <EstadoNovedad status={i.status} />
            <PrioridadNovedad priority={i.priority} />
            <span className="type-body-sm text-text-secondary">{t(`category.${i.category}`)}</span>
          </p>
          <p className="type-body">{i.description}</p>
          {i.explanation && <p className="type-body-sm text-text-secondary">{t("suggested", { text: i.explanation })}</p>}
          {d.suggestedPriority && d.suggestedPriority !== i.priority && (
            <p className="type-body-sm text-text-secondary">
              {t("changedFrom", { from: t(`priority.${d.suggestedPriority}`), by: d.priorityChangedBy ?? "" })}
            </p>
          )}
          {i.hasPhoto && (
            <div>
              <Button size="sm" variant="secondary" onClick={() => void verFoto()}>{t("seePhoto")}</Button>
            </div>
          )}
          {abierta && (
            <>
              <Select label={t("actions.priority")} value={i.priority === "unclassified" ? "" : i.priority} onChange={(e) => e.target.value && ejecutar({ id: id!, kind: "priority", priority: e.target.value as IncidentPriority })}>
                <option value="">{t("actions.choosePriority")}</option>
                {PRIORIDADES.map((p) => (
                  <option key={p} value={p}>{t(`priority.${p}`)}</option>
                ))}
              </Select>
              <TextArea label={t("actions.note")} help={t("actions.noteHelp")} name="nota" maxLength={300} value={nota} onChange={(e) => setNota(e.target.value)} />
              <div className="flex flex-wrap gap-2">
                {i.status === "new" && (
                  <Button size="sm" variant="secondary" loading={accion.isPending} onClick={() => ejecutar({ id: id!, kind: "status", status: "inReview", note: nota.trim() || undefined })}>{t("actions.review")}</Button>
                )}
                <Button size="sm" variant="secondary" disabled={!nota.trim()} onClick={() => ejecutar({ id: id!, kind: "note", note: nota.trim() })}>{t("actions.saveNote")}</Button>
                <Button size="sm" variant="ghost" loading={accion.isPending} onClick={() => ejecutar({ id: id!, kind: "status", status: "discarded", note: nota.trim() || undefined })}>{t("actions.discard")}</Button>
              </div>
            </>
          )}
          <section aria-label={t("log")}>
            <h3 className="type-label mb-2">{t("log")}</h3>
            <ul className="flex flex-col gap-2">
              {d.events.map((e, n) => (
                <li key={n} className="type-body-sm">
                  <span className="font-semibold">{t(`events.${e.kind}`)}</span> | {e.by} | {fechaCorta(e.at)}
                  {e.detail && <span className="block text-text-secondary">{e.detail}</span>}
                </li>
              ))}
            </ul>
          </section>
        </div>
      )}
    </Dialog>
  );
}
