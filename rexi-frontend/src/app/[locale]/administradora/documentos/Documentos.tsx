"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Plus } from "@phosphor-icons/react";
import { PageTitle } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Estado, type Tono } from "@/components/ui/Estado";
import { Field, Select } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { useAviso, type Avisar } from "@/components/ui/useAviso";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useUnansweredQuestions } from "@/modules/documents/hooks/useAssistant";
import { useAddVersion, useDocument, useDocuments, useRetireDocument, useUndoRetireDocument, useUploadDocument } from "@/modules/documents/hooks/useDocuments";
import { tamano } from "@/modules/documents/format";
import { documentService } from "@/modules/documents/services/documentService";
import type { DocumentKind, DocumentRow, IndexStatus, UnansweredQuestions } from "@/modules/documents/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";

const TONO_BOT: Record<IndexStatus, Tono> = { pending: "espera", ready: "bien", unreadable: "problema" };

const TIPOS: DocumentKind[] = ["regulation", "manual", "minutes", "other"];

/** A10 Documentos (openspec/changes/chatbot-reglamento; *Supuesto* hasta que el CEO apruebe el alcance): biblioteca del conjunto. */
export function Documentos() {
  const t = useTranslations("documentos");
  const listo = useRequireSession();
  const { id } = useActiveComplexId();
  const complexId = listo ? id : null;
  const sinRespuesta = useUnansweredQuestions(complexId);
  const q = useDocuments(complexId, sinRespuesta.data?.assistantAvailable);
  const [abierto, setAbierto] = useState<string | null>(null);
  const [nuevo, setNuevo] = useState(false);
  const { avisar, aviso } = useAviso();

  const columnas: Column<DocumentRow>[] = [
    { key: "titulo", header: t("cols.title"), mobile: "title", wide: true, emphasis: true, render: (r) => r.title },
    { key: "tipo", header: t("cols.kind"), render: (r) => t(`kind.${r.kind}`) },
    { key: "version", header: t("cols.version"), render: (r) => r.version },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (r) => <Estado tono={r.retired ? "cerrado" : "bien"}>{t(r.retired ? "state.retired" : "state.current")}</Estado> },
    { key: "vigencia", header: t("cols.effective"), render: (r) => fechaConAnio(r.effectiveFrom) },
    { key: "bot", header: t("cols.bot"), wide: true, render: (r) => (r.retired ? t("bot.unused") : <Estado tono={TONO_BOT[r.index]}>{t(`bot.${r.index}`)}</Estado>) },
  ];

  if (q.isError && !q.data)
    return (
      <>
        <PageTitle title={t("admin.title")} description={t("admin.description")} />
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
          {t("loadError")}
        </Banner>
      </>
    );

  return (
    <>
      <PageTitle title={t("admin.title")} description={t("admin.description")} aside={<Button icon={Plus} onClick={() => setNuevo(true)}>{t("upload.new")}</Button>} />
      {sinRespuesta.data && !sinRespuesta.data.assistantAvailable && <Banner tone="info">{t("botOff")}</Banner>}
      <DataTable
        caption={t("title")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(r) => r.id}
        loading={!q.data}
        actions={(r) => (
          <Button size="sm" variant="ghost" onClick={() => setAbierto(r.id)}>
            {t("open")} <span className="sr-only">{r.title}</span>
          </Button>
        )}
        empty={<EmptyState title={t("emptyTitle")} description={t("emptyDescription")} />}
      />
      <SinRespuesta datos={sinRespuesta.data} error={sinRespuesta.isError} onRetry={() => void sinRespuesta.refetch()} />
      {nuevo && <Subir complexId={complexId} onClose={() => setNuevo(false)} avisar={avisar} />}
      <Detalle complexId={complexId} id={abierto} onClose={() => setAbierto(null)} avisar={avisar} />
      {aviso}
    </>
  );
}

/** Lo que los residentes preguntaron y los documentos no responden. No dice quién preguntó. */
function SinRespuesta({ datos, error, onRetry }: { datos?: UnansweredQuestions; error: boolean; onRetry: () => void }) {
  const t = useTranslations("documentos");
  const [busca, setBusca] = useState("");
  const todas = datos?.questions ?? [];
  const filas = todas.filter((p) => p.text.toLocaleLowerCase("es").includes(busca.trim().toLocaleLowerCase("es")));
  return (
    <section aria-labelledby="sin-respuesta" className="flex flex-col gap-4">
      <div>
        <h2 id="sin-respuesta" className="type-title-3">{t("unanswered.title")}</h2>
        <p className="type-body-sm text-text-secondary">{t("unanswered.description")}</p>
      </div>
      {error && !datos ? (
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={onRetry}>{t("retry")}</Button>}>{t("unanswered.loadError")}</Banner>
      ) : (
        <>
          {todas.length > 10 && <Field label={t("unanswered.search")} type="search" value={busca} onChange={(e) => setBusca(e.target.value)} />}
          <DataTable
            caption={t("unanswered.title")}
            columns={[
              { key: "pregunta", header: t("unanswered.question"), mobile: "title", wide: true, render: (p) => p.text },
              { key: "dia", header: t("unanswered.askedOn"), render: (p) => fechaCorta(p.askedOn) },
            ]}
            rows={filas}
            rowKey={(p) => p.id}
            loading={!datos}
            pageSize={10}
            empty={<EmptyState title={t(busca ? "unanswered.noResults" : "unanswered.emptyTitle")} description={t(busca ? "unanswered.noResultsDescription" : "unanswered.emptyDescription")} />}
          />
        </>
      )}
    </section>
  );
}

const CAMPOS = { title: "titulo", kind: "tipo", version: "version", effectiveFrom: "vigencia", file: "archivo" };

function Subir({ complexId, onClose, avisar }: { complexId: string | null; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("documentos");
  const subir = useUploadDocument(complexId);
  const [titulo, setTitulo] = useState("");
  const [tipo, setTipo] = useState<DocumentKind | "">("");
  const [version, setVersion] = useState("");
  const [vigencia, setVigencia] = useState("");
  const [archivo, setArchivo] = useState<File | null>(null);
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    if (!titulo.trim()) e.titulo = t("form.titleRequired");
    if (!tipo) e.tipo = t("form.kindRequired");
    if (!version.trim()) e.version = t("form.versionRequired");
    if (!vigencia) e.vigencia = t("form.effectiveRequired");
    if (!archivo) e.archivo = t("form.fileRequired");
    setErrores(e);
    if (Object.keys(e).length) return;
    setError("");
    const form = new FormData();
    form.set("title", titulo.trim());
    form.set("kind", tipo);
    form.set("version", version.trim());
    form.set("effectiveFrom", vigencia);
    form.set("file", archivo!);
    subir.mutate(form, {
      onSuccess: () => {
        onClose();
        avisar(t("done.uploaded"));
      },
      onError: (err) => {
        const campos = fieldErrors(err, CAMPOS);
        if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
        setError(t("form.failed"));
      },
    });
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t("upload.new")}
      description={t("upload.help")}
      footer={
        <>
          <Button loading={subir.isPending} onClick={enviar}>{t("upload.send")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <Field label={t("form.title")} name="titulo" maxLength={150} value={titulo} error={errores.titulo} onChange={(e) => setTitulo(e.target.value)} />
        <Select label={t("form.kind")} value={tipo} error={errores.tipo} onChange={(e) => setTipo(e.target.value as DocumentKind | "")}>
          <option value="">{t("form.chooseKind")}</option>
          {TIPOS.map((k) => (
            <option key={k} value={k}>{t(`kind.${k}`)}</option>
          ))}
        </Select>
        <Field label={t("form.version")} help={t("form.versionHelp")} name="version" maxLength={20} value={version} error={errores.version} onChange={(e) => setVersion(e.target.value)} />
        <Field label={t("form.effective")} name="vigencia" type="date" value={vigencia} error={errores.vigencia} onChange={(e) => setVigencia(e.target.value)} />
        <FileField label={t("form.file")} accept="application/pdf" cta={t("form.fileCta")} help={t("form.fileHelp")} error={errores.archivo} onFile={setArchivo} />
      </div>
    </Dialog>
  );
}

function Detalle({ complexId, id, onClose, avisar }: { complexId: string | null; id: string | null; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("documentos");
  const q = useDocument(complexId, id);
  const retirar = useRetireDocument(complexId);
  const deshacer = useUndoRetireDocument(complexId);
  const [nueva, setNueva] = useState(false);
  const [error, setError] = useState("");
  const d = q.data?.document;

  function cerrar() {
    setNueva(false);
    setError("");
    onClose();
  }

  function retirarlo() {
    setError("");
    retirar.mutate(id!, {
      onSuccess: () => {
        const retirado = id!;
        cerrar();
        avisar(t("done.retired"), () => deshacer.mutateAsync(retirado));
      },
      onError: (e) => setError(isApiError(e) && e.status === 409 ? e.title : t("failed")),
    });
  }

  return (
    <>
      <Dialog
        open={id !== null && !nueva}
        onOpenChange={(o) => !o && cerrar()}
        title={d?.title ?? t("title")}
        description={d ? `${t(`kind.${d.kind}`)} | ${d.version}` : undefined}
        footer={
          <>
            {d && !d.retired && <Button onClick={() => setNueva(true)}>{t("upload.newVersion")}</Button>}
            <Button variant="ghost" onClick={cerrar}>{t("close")}</Button>
          </>
        }
      >
        {q.isError ? (
          <Banner tone="error">{t("loadError")}</Banner>
        ) : !q.data || !d ? null : (
          <div className="flex flex-col gap-4">
            {error && <Banner tone="error">{error}</Banner>}
            <p className="flex flex-wrap gap-2">
              <Estado tono={d.retired ? "cerrado" : "bien"}>{t(d.retired ? "state.retired" : "state.current")}</Estado>
            </p>
            {!d.retired && (
              <p className="flex flex-wrap items-center gap-2 type-body-sm text-text-secondary">
                {t("cols.bot")} <Estado tono={TONO_BOT[d.index]}>{t(`bot.${d.index}`)}</Estado>
              </p>
            )}
            {!d.retired && d.index === "unreadable" && <Banner tone="warning">{t("bot.unreadableHelp")}</Banner>}
            <section aria-label={t("history")}>
              <h3 className="type-label mb-2">{t("history")}</h3>
              <ul className="flex flex-col gap-3">
                {q.data.versions.map((v) => (
                  <li key={v.id} className="flex flex-wrap items-center justify-between gap-2 type-body-sm">
                    <span>
                      <span className="font-semibold">{v.version}</span> | {fechaConAnio(v.effectiveFrom)} | {tamano(v.sizeBytes)}
                      <span className="block text-text-secondary">{v.uploadedBy} | {fechaConAnio(v.uploadedAt)}{v.current && !d.retired ? ` | ${t("state.current")}` : ""}</span>
                    </span>
                    <Button size="sm" variant="secondary" onClick={() => void documentService.open(complexId!, d.id, v.id)}>
                      {t("download")} <span className="sr-only">{v.version}</span>
                    </Button>
                  </li>
                ))}
              </ul>
            </section>
            {!d.retired && (
              <div>
                <Button size="sm" variant="ghost" loading={retirar.isPending} onClick={retirarlo}>{t("retire")}</Button>
              </div>
            )}
          </div>
        )}
      </Dialog>
      {nueva && id && <NuevaVersion complexId={complexId} id={id} onClose={() => setNueva(false)} onSaved={() => { cerrar(); avisar(t("done.version")); }} />}
    </>
  );
}

function NuevaVersion({ complexId, id, onClose, onSaved }: { complexId: string | null; id: string; onClose: () => void; onSaved: () => void }) {
  const t = useTranslations("documentos");
  const agregar = useAddVersion(complexId);
  const [version, setVersion] = useState("");
  const [vigencia, setVigencia] = useState("");
  const [archivo, setArchivo] = useState<File | null>(null);
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    if (!version.trim()) e.version = t("form.versionRequired");
    if (!vigencia) e.vigencia = t("form.effectiveRequired");
    if (!archivo) e.archivo = t("form.fileRequired");
    setErrores(e);
    if (Object.keys(e).length) return;
    setError("");
    const form = new FormData();
    form.set("version", version.trim());
    form.set("effectiveFrom", vigencia);
    form.set("file", archivo!);
    agregar.mutate({ id, form }, {
      onSuccess: onSaved,
      onError: (err) => {
        const campos = fieldErrors(err, CAMPOS);
        if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
        setError(isApiError(err) && err.status === 409 ? err.title : t("form.failed"));
      },
    });
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t("upload.newVersion")}
      description={t("upload.versionHelp")}
      footer={
        <>
          <Button loading={agregar.isPending} onClick={enviar}>{t("upload.send")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <Field label={t("form.version")} help={t("form.versionHelp")} name="version" maxLength={20} value={version} error={errores.version} onChange={(e) => setVersion(e.target.value)} />
        <Field label={t("form.effective")} name="vigencia" type="date" value={vigencia} error={errores.vigencia} onChange={(e) => setVigencia(e.target.value)} />
        <FileField label={t("form.file")} accept="application/pdf" cta={t("form.fileCta")} help={t("form.fileHelp")} error={errores.archivo} onFile={setArchivo} />
      </div>
    </Dialog>
  );
}
