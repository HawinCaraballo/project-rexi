"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Plus } from "@phosphor-icons/react";
import { PageTitle } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Checkbox, ChoiceGroup } from "@/components/ui/Choice";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Field, Select, TextArea } from "@/components/ui/Field";
import { useAviso, type Avisar } from "@/components/ui/useAviso";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta, hoy } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { EstadoEncuesta } from "@/modules/surveys/EstadoEncuesta";
import { useComplexSurveys, useCreateSurvey, useEndSurvey, useSurvey } from "@/modules/surveys/hooks/useSurveys";
import type { SurveyRow } from "@/modules/surveys/types";
import { useActiveComplexId, useStructure } from "@/modules/residential/hooks/useResidential";

/** A7 Encuestas (openspec/changes/encuestas-votaciones; *Supuesto* hasta que el CEO apruebe el alcance): consultas no vinculantes, un voto por unidad. */
export function Encuestas() {
  const t = useTranslations("encuestas");
  const listo = useRequireSession();
  const { id } = useActiveComplexId();
  const complexId = listo ? id : null;
  const q = useComplexSurveys(complexId);
  const [abierta, setAbierta] = useState<string | null>(null);
  const [nueva, setNueva] = useState(false);
  const { avisar, aviso } = useAviso();

  const columnas: Column<SurveyRow>[] = [
    { key: "pregunta", header: t("cols.question"), mobile: "title", wide: true, render: (s) => s.question },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (s) => <EstadoEncuesta status={s.status} /> },
    { key: "audiencia", header: t("cols.audience"), render: (s) => s.audience },
    { key: "votos", header: t("cols.votes"), numeric: true, emphasis: true, render: (s) => `${s.votes} / ${s.eligible}` },
    { key: "cierre", header: t("cols.closes"), render: (s) => fechaCorta(s.closesAt) },
  ];

  if (q.isError && !q.data)
    return (
      <>
        <PageTitle title={t("title")} description={t("description")} />
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
          {t("loadError")}
        </Banner>
      </>
    );

  return (
    <>
      <PageTitle title={t("title")} description={t("description")} aside={<Button icon={Plus} onClick={() => setNueva(true)}>{t("new")}</Button>} />
      <Banner tone="info">{t("notBinding")}</Banner>
      <DataTable
        caption={t("title")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(s) => s.id}
        loading={!q.data}
        actions={(s) => (
          <Button size="sm" variant="ghost" onClick={() => setAbierta(s.id)}>
            {t("open")} <span className="sr-only">{s.question}</span>
          </Button>
        )}
        empty={<EmptyState title={t("empty.title")} description={t("empty.description")} />}
      />
      {nueva && <Nueva complexId={complexId} onClose={() => setNueva(false)} avisar={avisar} />}
      <Detalle complexId={complexId} id={abierta} onClose={() => setAbierta(null)} avisar={avisar} />
      {aviso}
    </>
  );
}

// ───────────── Nueva encuesta ─────────────

function Nueva({ complexId, onClose, avisar }: { complexId: string | null; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("encuestas");
  const crear = useCreateSurvey(complexId);
  const estructura = useStructure(complexId, undefined, 1, 1);
  const [pregunta, setPregunta] = useState("");
  const [opciones, setOpciones] = useState(["", ""]);
  const [audiencia, setAudiencia] = useState<"0" | "1">("0");
  const [torres, setTorres] = useState<string[]>([]);
  const [cierre, setCierre] = useState("");
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    const llenas = opciones.map((o) => o.trim()).filter(Boolean);
    if (!pregunta.trim()) e.question = t("form.questionRequired");
    if (llenas.length < 2) e.options = t("form.optionsRequired");
    else if (new Set(llenas.map((o) => o.toLowerCase())).size !== llenas.length) e.options = t("form.optionsRepeated");
    if (audiencia === "1" && torres.length === 0) e.audience = t("form.towerRequired");
    if (!cierre) e.closesAt = t("form.closeRequired");
    else if (cierre < hoy()) e.closesAt = t("form.closePast");
    setErrores(e);
    if (Object.keys(e).length) return;
    setError("");
    crear.mutate(
      { question: pregunta.trim(), options: llenas, audience: Number(audiencia) as 0 | 1, towerIds: audiencia === "1" ? torres : [], closesAt: `${cierre}T23:59:00-05:00` },
      {
        onSuccess: () => {
          onClose();
          avisar(t("done.published"));
        },
        onError: (err) => {
          const campos = fieldErrors(err, { question: "question", options: "options", audience: "audience", closesAt: "closesAt" });
          if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
          setError(t("form.failed"));
        },
      },
    );
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t("form.title")}
      description={t("notBinding")}
      footer={
        <>
          <Button loading={crear.isPending} onClick={enviar}>{t("form.publish")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <Field label={t("form.question")} name="pregunta" maxLength={200} value={pregunta} error={errores.question} onChange={(e) => setPregunta(e.target.value)} />
        <ChoiceGroup legend={t("form.options")} help={t("form.optionsHelp")} error={errores.options}>
          {opciones.map((o, i) => (
            <div key={i} className="flex items-end gap-2">
              <Field
                className="flex-1"
                label={t("form.option", { n: i + 1 })}
                name={`opcion-${i}`}
                maxLength={100}
                value={o}
                onChange={(e) => setOpciones((p) => p.map((x, j) => (j === i ? e.target.value : x)))}
              />
              {opciones.length > 2 && (
                <Button variant="ghost" onClick={() => setOpciones((p) => p.filter((_, j) => j !== i))}>
                  {t("form.removeOption")} <span className="sr-only">{i + 1}</span>
                </Button>
              )}
            </div>
          ))}
          {opciones.length < 10 && (
            <div>
              <Button variant="secondary" size="sm" onClick={() => setOpciones((p) => [...p, ""])}>{t("form.addOption")}</Button>
            </div>
          )}
        </ChoiceGroup>
        <Select label={t("form.audience")} value={audiencia} onChange={(e) => setAudiencia(e.target.value as "0" | "1")}>
          <option value="0">{t("form.allComplex")}</option>
          <option value="1">{t("form.towers")}</option>
        </Select>
        {audiencia === "1" && (
          <ChoiceGroup legend={t("form.chooseTowers")} error={errores.audience}>
            {(estructura.data?.towers ?? []).map((x) => (
              <Checkbox
                key={x.id}
                label={x.name}
                checked={torres.includes(x.id)}
                onChange={(e) => setTorres((p) => (e.target.checked ? [...p, x.id] : p.filter((i) => i !== x.id)))}
              />
            ))}
          </ChoiceGroup>
        )}
        <Field label={t("form.closes")} help={t("form.closesHelp")} name="cierre" type="date" min={hoy()} value={cierre} error={errores.closesAt} onChange={(e) => setCierre(e.target.value)} />
      </div>
    </Dialog>
  );
}

// ───────────── Resultados, cierre y cancelación ─────────────

function Detalle({ complexId, id, onClose, avisar }: { complexId: string | null; id: string | null; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("encuestas");
  const q = useSurvey(complexId, id);
  const terminar = useEndSurvey(complexId);
  const [accion, setAccion] = useState<"close" | "cancel" | null>(null);
  const [motivo, setMotivo] = useState("");
  const [campo, setCampo] = useState("");
  const [error, setError] = useState("");
  const s = q.data;

  function cerrar() {
    setAccion(null);
    setMotivo("");
    setCampo("");
    setError("");
    onClose();
  }

  function confirmar() {
    if (accion === "cancel" && !motivo.trim()) return setCampo(t("cancelDialog.required"));
    setCampo("");
    terminar.mutate(
      { id: id!, reason: accion === "cancel" ? motivo.trim() : undefined },
      {
        // Sin «Deshacer»: cerrar publica los resultados y ninguna de las dos se revierte en la API. Las dos ya piden confirmar.
        onSuccess: () => {
          cerrar();
          avisar(t(accion === "cancel" ? "done.cancelled" : "done.closed"));
        },
        // Un 409 (ya cerró o la cancelaron) trae su título listo para mostrar.
        onError: (e) => setError(isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(". ") : t("failed")),
      },
    );
  }

  return (
    <>
      <Dialog
        open={id !== null && accion === null}
        onOpenChange={(o) => !o && cerrar()}
        title={s?.question ?? t("title")}
        description={s ? `${s.audience} | ${t("closesOn", { date: fechaConAnio(s.closesAt) })}` : undefined}
        footer={
          <>
            {s?.status === "open" && <Button onClick={() => setAccion("close")}>{t("closeNow")}</Button>}
            <Button variant="ghost" onClick={cerrar}>{t("close")}</Button>
          </>
        }
        destructive={s?.status === "open" ? <Button variant="danger" onClick={() => setAccion("cancel")}>{t("cancelSurvey")}</Button> : undefined}
      >
        {q.isError ? (
          <Banner tone="error">{t("loadError")}</Banner>
        ) : !s ? null : (
          <div className="flex flex-col gap-4">
            <p className="flex items-center gap-2"><EstadoEncuesta status={s.status} /></p>
            {s.cancelReason && <p className="type-body">{t("cancelledReason", { reason: s.cancelReason })}</p>}
            {s.status !== "cancelled" && (
              <>
                <p className="type-body font-medium">{t("participation", { percent: s.participation, votes: s.votes, eligible: s.eligible })}</p>
                <ul className="flex flex-col gap-2">
                  {s.options.map((o) => (
                    <li key={o.id} className="grid grid-cols-[minmax(6rem,12rem)_1fr_auto] items-center gap-3 type-body-sm">
                      <span>{o.text}</span>
                      <span aria-hidden className="h-2 overflow-hidden rounded-full bg-surface-subtle">
                        <span className="block h-full rounded-full bg-primary" style={{ width: `${o.percent}%` }} />
                      </span>
                      <span className="text-right font-semibold tabular-nums">{o.votes} | {o.percent} %</span>
                    </li>
                  ))}
                </ul>
                <p className="type-body-sm text-text-secondary">{t("secret")}</p>
              </>
            )}
          </div>
        )}
      </Dialog>

      <Dialog
        open={accion !== null}
        onOpenChange={(o) => !o && setAccion(null)}
        title={accion === "cancel" ? t("cancelDialog.title") : t("closeDialog.title")}
        description={accion === "cancel" ? t("cancelDialog.description") : t("closeDialog.description")}
        footer={
          <>
            <Button variant={accion === "cancel" ? "danger" : "primary"} loading={terminar.isPending} onClick={confirmar}>
              {accion === "cancel" ? t("cancelDialog.confirm") : t("closeDialog.confirm")}
            </Button>
            <Button variant="ghost" onClick={() => setAccion(null)}>{t("back")}</Button>
          </>
        }
      >
        <div className="flex flex-col gap-4">
          {error && <Banner tone="error">{error}</Banner>}
          {accion === "cancel" && <TextArea label={t("cancelDialog.reason")} name="motivo" maxLength={300} value={motivo} error={campo} onChange={(e) => setMotivo(e.target.value)} />}
        </div>
      </Dialog>
    </>
  );
}
