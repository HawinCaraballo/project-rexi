"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ChoiceGroup, Radio } from "@/components/ui/Choice";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Select } from "@/components/ui/Field";
import { isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { EstadoEncuesta } from "@/modules/surveys/EstadoEncuesta";
import { useMySurveys, useVoteSurvey } from "@/modules/surveys/hooks/useSurveys";
import type { MySurvey } from "@/modules/surveys/types";

/** C8 Encuestas (openspec/changes/encuestas-votaciones): las de mi audiencia, votar por mi unidad y los resultados al cerrar. */
export function MisEncuestas() {
  const t = useTranslations("encuestas");
  const listo = useRequireSession();
  const q = useMySurveys(listo);
  const [abierta, setAbierta] = useState<string | null>(null);
  const [aviso, setAviso] = useState("");
  const encuesta = q.data?.find((s) => s.id === abierta) ?? null;

  const columnas: Column<MySurvey>[] = [
    { key: "pregunta", header: t("cols.question"), mobile: "title", render: (s) => s.question },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (s) => <EstadoEncuesta status={s.status} /> },
    { key: "cierre", header: t("cols.closes"), render: (s) => fechaCorta(s.closesAt) },
    { key: "mio", header: t("mine.myVote"), render: (s) => (s.units.some((u) => u.votedOptionId) ? t("mine.voted") : s.canVote ? t("mine.pending") : "") },
  ];

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );

  return (
    <>
      <Banner tone="info">{t("notBinding")}</Banner>
      {aviso && <p role="status" className="type-body">{aviso}</p>}
      <DataTable
        caption={t("mine.title")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(s) => s.id}
        loading={!q.data}
        actions={(s) => (
          <Button size="sm" variant="ghost" onClick={() => { setAviso(""); setAbierta(s.id); }}>
            {s.canVote ? t("mine.vote") : t("open")} <span className="sr-only">{s.question}</span>
          </Button>
        )}
        empty={<EmptyState title={t("mine.emptyTitle")} description={t("mine.emptyDescription")} />}
      />
      {encuesta && <Votar key={encuesta.id} encuesta={encuesta} onClose={() => setAbierta(null)} onVoted={() => setAviso(t("mine.saved"))} />}
    </>
  );
}

function Votar({ encuesta: s, onClose, onVoted }: { encuesta: MySurvey; onClose: () => void; onVoted: () => void }) {
  const t = useTranslations("encuestas");
  const votar = useVoteSurvey();
  const [unidad, setUnidad] = useState(s.units[0]?.unitId ?? "");
  const actual = s.units.find((u) => u.unitId === unidad)?.votedOptionId ?? null;
  const [opcion, setOpcion] = useState<string | null>(actual);
  const [campo, setCampo] = useState("");
  const [error, setError] = useState("");

  function elegirUnidad(id: string) {
    setUnidad(id);
    setOpcion(s.units.find((u) => u.unitId === id)?.votedOptionId ?? null);
  }

  function enviar() {
    if (!opcion) return setCampo(t("mine.required"));
    setCampo("");
    setError("");
    votar.mutate(
      { id: s.id, optionId: opcion, unitId: unidad || undefined },
      {
        onSuccess: () => {
          onVoted();
          onClose();
        },
        // Un 409 (ya cerró) trae su título listo para mostrar.
        onError: (e) => setError(isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(". ") : t("mine.failed")),
      },
    );
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={s.question}
      description={t("closesOn", { date: fechaConAnio(s.closesAt) })}
      footer={
        <>
          {s.canVote && <Button loading={votar.isPending} onClick={enviar}>{actual ? t("mine.change") : t("mine.send")}</Button>}
          <Button variant="ghost" onClick={onClose}>{t("close")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <p className="flex items-center gap-2"><EstadoEncuesta status={s.status} /></p>
        {s.cancelReason && <p className="type-body">{t("cancelledReason", { reason: s.cancelReason })}</p>}
        {s.canVote && (
          <>
            <p className="type-body-sm text-text-secondary">{t("mine.oneVote")}</p>
            {s.units.length > 1 && (
              <Select label={t("mine.unit")} value={unidad} onChange={(e) => elegirUnidad(e.target.value)}>
                {s.units.map((u) => (
                  <option key={u.unitId} value={u.unitId}>{u.unit}</option>
                ))}
              </Select>
            )}
            <ChoiceGroup legend={t("mine.choose")} error={campo}>
              {s.options.map((o) => (
                <Radio key={o.id} name="opcion" label={o.text} checked={opcion === o.id} onChange={() => setOpcion(o.id)} />
              ))}
            </ChoiceGroup>
          </>
        )}
        {s.status === "closed" && (
          <>
            {s.participation !== null && <p className="type-body font-medium">{t("mine.participation", { percent: s.participation })}</p>}
            <ul className="flex flex-col gap-2">
              {s.options.map((o) => (
                <li key={o.id} className="grid grid-cols-[minmax(6rem,12rem)_1fr_auto] items-center gap-3 type-body-sm">
                  <span>{o.text}</span>
                  <span aria-hidden className="h-2 overflow-hidden rounded-full bg-surface-subtle">
                    <span className="block h-full rounded-full bg-primary" style={{ width: `${o.percent ?? 0}%` }} />
                  </span>
                  <span className="text-right font-semibold tabular-nums">{o.votes} | {o.percent} %</span>
                </li>
              ))}
            </ul>
          </>
        )}
        {!s.canVote && s.status === "open" && <p className="type-body-sm text-text-secondary">{t("mine.closedSoon")}</p>}
      </div>
    </Dialog>
  );
}
