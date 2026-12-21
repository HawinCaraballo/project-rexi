"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Dialog } from "@/components/ui/Dialog";
import { Field, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { fieldErrors } from "@/lib/apiErrors";
import { useReportIncident } from "../hooks/useIncidents";

/** Formulario para reportar una novedad (residente o portería). Lleva el aviso de emergencia: «Si hay peligro, llama al 123». */
export function ReportarNovedad({ from, onClose, onSent }: { from: "resident" | "gate"; onClose: () => void; onSent: () => void }) {
  const t = useTranslations("novedades");
  const reportar = useReportIncident(from);
  const [lugar, setLugar] = useState("");
  const [descripcion, setDescripcion] = useState("");
  const [foto, setFoto] = useState<File | null>(null);
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    if (!lugar.trim()) e.location = t("form.locationRequired");
    if (descripcion.trim().length < 10) e.description = t("form.descriptionShort");
    setErrores(e);
    if (Object.keys(e).length) return;
    setError("");
    const form = new FormData();
    form.set("location", lugar.trim());
    form.set("description", descripcion.trim());
    if (foto) form.set("photo", foto);
    reportar.mutate(form, {
      onSuccess: () => {
        onSent();
        onClose();
      },
      onError: (err) => {
        const campos = fieldErrors(err, { location: "location", description: "description", complexId: "location" });
        if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
        setError(t("form.failed"));
      },
    });
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t("form.title")}
      description={t("form.help")}
      footer={
        <>
          <Button loading={reportar.isPending} onClick={enviar}>{t("form.send")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        <Banner tone="warning">{t("form.danger")}</Banner>
        {error && <Banner tone="error">{error}</Banner>}
        <Field label={t("form.location")} help={t("form.locationHelp")} name="lugar" maxLength={100} value={lugar} error={errores.location} onChange={(e) => setLugar(e.target.value)} />
        <TextArea label={t("form.description")} name="descripcion" maxLength={1000} value={descripcion} error={errores.description} onChange={(e) => setDescripcion(e.target.value)} />
        <FileField label={t("form.photo")} accept="image/jpeg,image/png,image/webp,image/heic" cta={t("form.photoCta")} help={t("form.photoHelp")} onFile={setFoto} />
      </div>
    </Dialog>
  );
}
