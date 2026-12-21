"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { formatCOP } from "@/lib/format";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { EstadoMulta } from "@/modules/fines/EstadoMulta";
import { useAppealFine, useMyFine, useMyFines } from "@/modules/fines/hooks/useFines";
import type { FineRow } from "@/modules/fines/types";

/** C7 Mis multas (openspec/changes/agregar-multas): las aprobadas de la unidad, con su plazo, y la apelación. */
export function MisMultas() {
  const t = useTranslations("multas");
  const listo = useRequireSession();
  const q = useMyFines(listo);
  const [abierta, setAbierta] = useState<string | null>(null);
  const [aviso, setAviso] = useState("");

  const columnas: Column<FineRow>[] = [
    { key: "falta", header: t("cols.offense"), mobile: "title", render: (f) => f.offense },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (f) => <EstadoMulta status={f.status} /> },
    { key: "valor", header: t("cols.amount"), numeric: true, emphasis: true, render: (f) => (f.amount === null ? t("noAmount") : formatCOP(f.amount)) },
    { key: "plazo", header: t("cols.deadline"), render: (f) => (f.status === "approved" && f.appealDeadline ? fechaConAnio(f.appealDeadline) : "") },
  ];

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );

  return (
    <>
      {aviso && <p role="status" className="type-body">{aviso}</p>}
      <DataTable
        caption={t("mine.title")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(f) => f.id}
        loading={!q.data}
        actions={(f) => (
          <Button size="sm" variant="ghost" onClick={() => setAbierta(f.id)}>
            {t("open")} <span className="sr-only">{f.offense}</span>
          </Button>
        )}
        empty={<EmptyState title={t("mine.emptyTitle")} description={t("mine.emptyDescription")} />}
      />
      <Detalle id={abierta} onClose={() => setAbierta(null)} onAppealed={() => setAviso(t("mine.appealSent"))} />
    </>
  );
}

function Detalle({ id, onClose, onAppealed }: { id: string | null; onClose: () => void; onAppealed: () => void }) {
  const t = useTranslations("multas");
  const q = useMyFine(id);
  const apelar = useAppealFine();
  const [apelando, setApelando] = useState(false);
  const [motivo, setMotivo] = useState("");
  const [archivo, setArchivo] = useState<File | null>(null);
  const [campo, setCampo] = useState("");
  const [error, setError] = useState("");
  const f = q.data;

  function cerrar() {
    setApelando(false);
    setError("");
    setCampo("");
    onClose();
  }

  function enviar() {
    if (!motivo.trim()) return setCampo(t("mine.appealRequired"));
    setCampo("");
    const form = new FormData();
    form.set("reason", motivo.trim());
    if (archivo) form.set("file", archivo);
    apelar.mutate(
      { id: id!, form },
      {
        onSuccess: () => {
          setMotivo("");
          setArchivo(null);
          cerrar();
          onAppealed();
        },
        // 409: el plazo terminó o ya se apeló; el título viene listo para mostrar.
        onError: (e) => setError(isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(". ") : t("mine.appealFailed")),
      },
    );
  }

  return (
    <>
      <Dialog
        open={id !== null && !apelando}
        onOpenChange={(o) => !o && cerrar()}
        title={f ? f.offense : t("mine.title")}
        footer={
          <>
            {f?.canAppeal && <Button onClick={() => { setError(""); setApelando(true); }}>{t("mine.appeal")}</Button>}
            <Button variant="ghost" onClick={cerrar}>{t("close")}</Button>
          </>
        }
      >
        {q.isError ? (
          <Banner tone="error">{t("loadError")}</Banner>
        ) : !f ? null : (
          <div className="flex flex-col gap-4">
            <p className="flex items-center gap-2"><EstadoMulta status={f.status} /> <span className="type-body font-medium">{f.amount === null ? t("noAmount") : formatCOP(f.amount)}</span></p>
            <section>
              <h3 className="type-label">{t("detail.description")}</h3>
              <p className="type-body">{f.description}</p>
            </section>
            {f.status === "approved" && f.appealDeadline && <p className="type-body-sm text-text-secondary">{t("detail.deadline", { date: fechaConAnio(f.appealDeadline) })}</p>}
            {f.appealReason && (
              <section>
                <h3 className="type-label">{t("detail.appealTitle")}</h3>
                <p className="type-body">{f.appealReason}</p>
                {f.appealedAt && <p className="type-body-sm text-text-secondary">{fechaCorta(f.appealedAt)}</p>}
              </section>
            )}
            {f.appealResolution && (
              <section>
                <h3 className="type-label">{t("mine.resolution")}</h3>
                <p className="type-body">{f.appealResolution}</p>
              </section>
            )}
            {f.status === "charged" && <p className="type-body-sm text-text-secondary">{t("mine.chargedNote")}</p>}
          </div>
        )}
      </Dialog>

      <Dialog
        open={apelando}
        onOpenChange={(o) => !o && setApelando(false)}
        title={t("mine.appealTitle")}
        description={t("mine.appealDescription")}
        footer={
          <>
            <Button loading={apelar.isPending} onClick={enviar}>{t("mine.appealSend")}</Button>
            <Button variant="ghost" onClick={() => setApelando(false)}>{t("decide.back")}</Button>
          </>
        }
      >
        <div className="flex flex-col gap-4">
          {error && <Banner tone="error">{error}</Banner>}
          <TextArea label={t("mine.appealReason")} name="motivo" maxLength={500} value={motivo} error={campo} onChange={(e) => setMotivo(e.target.value)} />
          <FileField label={t("mine.appealFile")} name="soporte" accept=".pdf,image/jpeg,image/png" cta={t("mine.appealFileCta")} help={t("mine.appealFileHelp")} onFile={setArchivo} />
        </div>
      </Dialog>
    </>
  );
}
