"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Field, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Link } from "@/i18n/navigation";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { EstadoTicket } from "@/modules/maintenance/Estados";
import { useAnswerMyTicket, useCreateMyTicket, useMyTickets } from "@/modules/maintenance/hooks/useMaintenance";
import { myMaintenanceService } from "@/modules/maintenance/services/maintenanceService";
import type { MyTicket } from "@/modules/maintenance/types";

/** C9 Mantenimiento (openspec/changes/tickets-mantenimiento; *Supuesto* hasta que el CEO apruebe el alcance): pedir arreglos de zonas comunes y seguirlos. */
export function MisSolicitudes() {
  const t = useTranslations("mantenimiento");
  const listo = useRequireSession();
  const q = useMyTickets(listo);
  const [abierta, setAbierta] = useState<string | null>(null);
  const [nueva, setNueva] = useState(false);
  const [aviso, setAviso] = useState("");
  const ticket = q.data?.find((x) => x.id === abierta) ?? null;

  const columnas: Column<MyTicket>[] = [
    { key: "codigo", header: t("cols.code"), emphasis: true, render: (r) => r.code },
    { key: "zona", header: t("cols.area"), mobile: "title", render: (r) => r.area },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (r) => <EstadoTicket status={r.status} /> },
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
      <Banner tone="info">
        {t("mine.pqrsHint")} <Link href="/residente/pqrs" className="underline">{t("mine.pqrsLink")}</Link>
      </Banner>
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
          <Button size="sm" variant="ghost" onClick={() => { setAviso(""); setAbierta(r.id); }}>
            {t("open")} <span className="sr-only">{r.code}</span>
          </Button>
        )}
        empty={<EmptyState title={t("mine.emptyTitle")} description={t("mine.emptyDescription")} />}
      />
      {nueva && <Nueva onClose={() => setNueva(false)} onSent={() => setAviso(t("mine.sent"))} />}
      {ticket && <Detalle key={ticket.id} ticket={ticket} onClose={() => setAbierta(null)} onAnswered={(m) => setAviso(m)} />}
    </>
  );
}

function Nueva({ onClose, onSent }: { onClose: () => void; onSent: () => void }) {
  const t = useTranslations("mantenimiento");
  const crear = useCreateMyTicket();
  const [zona, setZona] = useState("");
  const [descripcion, setDescripcion] = useState("");
  const [foto, setFoto] = useState<File | null>(null);
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    if (!zona.trim()) e.area = t("form.areaRequired");
    if (descripcion.trim().length < 10) e.description = t("form.descriptionShort");
    setErrores(e);
    if (Object.keys(e).length) return;
    setError("");
    const form = new FormData();
    form.set("area", zona.trim());
    form.set("description", descripcion.trim());
    if (foto) form.set("photo", foto);
    crear.mutate(form, {
      onSuccess: () => {
        onSent();
        onClose();
      },
      onError: (err) => {
        const campos = fieldErrors(err, { area: "area", description: "description", complexId: "area" });
        if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
        setError(t("form.failed"));
      },
    });
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t("mine.new")}
      description={t("mine.formHelp")}
      footer={
        <>
          <Button loading={crear.isPending} onClick={enviar}>{t("form.send")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <Field label={t("form.area")} help={t("form.areaHelp")} name="zona" maxLength={100} value={zona} error={errores.area} onChange={(e) => setZona(e.target.value)} />
        <TextArea label={t("form.description")} name="descripcion" maxLength={1000} value={descripcion} error={errores.description} onChange={(e) => setDescripcion(e.target.value)} />
        <FileField label={t("form.photo")} accept="image/jpeg,image/png,image/webp,image/heic" cta={t("form.photoCta")} help={t("form.photoHelp")} onFile={setFoto} />
      </div>
    </Dialog>
  );
}

function Detalle({ ticket: x, onClose, onAnswered }: { ticket: MyTicket; onClose: () => void; onAnswered: (m: string) => void }) {
  const t = useTranslations("mantenimiento");
  const responder = useAnswerMyTicket();
  const [error, setError] = useState("");

  function responderA(reopen: boolean) {
    setError("");
    responder.mutate(
      { id: x.id, reopen },
      {
        onSuccess: () => {
          onAnswered(reopen ? t("mine.reopened") : t("mine.confirmed"));
          onClose();
        },
        // Un 409 (ya la reabriste una vez) trae su título listo para mostrar.
        onError: (e) => setError(isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(" ") : t("failed")),
      },
    );
  }

  async function verFoto() {
    window.open(await myMaintenanceService.photo(x.id), "_blank", "noopener");
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={`${x.code} | ${x.area}`}
      description={fechaCorta(x.createdAt)}
      footer={
        <>
          {x.canConfirm && <Button loading={responder.isPending} onClick={() => responderA(false)}>{t("mine.confirm")}</Button>}
          <Button variant="ghost" onClick={onClose}>{t("close")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <p className="flex items-center gap-2"><EstadoTicket status={x.status} /></p>
        <p className="type-body">{x.description}</p>
        {x.lastNote && <p className="type-body-sm"><span className="font-semibold">{t("mine.lastNote")}</span> {x.lastNote}</p>}
        {x.hasPhoto && (
          <div>
            <Button size="sm" variant="secondary" onClick={() => void verFoto()}>{t("seePhoto")}</Button>
          </div>
        )}
        {x.canConfirm && (
          <div className="flex flex-col gap-2">
            <p className="type-body-sm text-text-secondary">{t("mine.resolvedHelp")}</p>
            {x.canReopen && (
              <div>
                <Button variant="secondary" loading={responder.isPending} onClick={() => responderA(true)}>{t("mine.reopen")}</Button>
              </div>
            )}
          </div>
        )}
      </div>
    </Dialog>
  );
}
