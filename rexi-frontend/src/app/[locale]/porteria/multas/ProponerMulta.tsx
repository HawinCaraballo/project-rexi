"use client";

import { useState, type FormEvent } from "react";
import { useTranslations } from "next-intl";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Combobox } from "@/components/ui/Combobox";
import { Field, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Panel } from "@/app/_wireframes/Shell";
import { EstadoMulta } from "@/modules/fines/EstadoMulta";
import { useGateFines, useProposeFine } from "@/modules/fines/hooks/useFines";
import { fieldErrors } from "@/lib/apiErrors";
import { fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useGateUnits } from "@/modules/gate/hooks/useGate";

type Campos = "unidad" | "falta" | "descripcion";

/** B6 Proponer multa (openspec/changes/agregar-multas). Portería nunca ve valores: la administración los fija al aprobar. */
export function ProponerMulta() {
  const t = useTranslations("multas");
  const listo = useRequireSession();
  const unidades = useGateUnits(listo);
  const propuestas = useGateFines(listo);
  const proponer = useProposeFine();
  const [unidad, setUnidad] = useState<string | null>(null);
  const [errores, setErrores] = useState<Partial<Record<Campos, string>>>({});
  const [fallo, setFallo] = useState(false);
  const [enviada, setEnviada] = useState(false);
  const [formKey, setFormKey] = useState(0);
  const opciones = (unidades.data ?? []).map((u) => ({ value: u.id, label: u.label }));

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const falta = String(d.get("falta") ?? "").trim();
    const que = String(d.get("descripcion") ?? "").trim();
    const next: Partial<Record<Campos, string>> = {
      unidad: unidad ? undefined : t("gate.unitRequired"),
      falta: falta ? undefined : t("gate.offenseRequired"),
      descripcion: que ? undefined : t("gate.descriptionRequired"),
    };
    setErrores(next);
    if (next.unidad || next.falta || next.descripcion) return;
    const form = new FormData();
    form.set("unitId", unidad!);
    form.set("offense", falta);
    form.set("description", que);
    const foto = d.get("foto");
    if (foto instanceof File && foto.size > 0) form.set("photo", foto);
    setFallo(false);
    proponer.mutate(form, {
      onSuccess: () => {
        setEnviada(true);
        setUnidad(null);
        setFormKey((k) => k + 1);
      },
      onError: (error) => {
        const campos = fieldErrors(error, { unitId: "unidad", offense: "falta", description: "descripcion" } as const);
        if (Object.keys(campos).length) setErrores(campos);
        else setFallo(true);
      },
    });
  }

  return (
    <div className="flex flex-col gap-6">
      <form key={formKey} noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
        {fallo && <Banner tone="error">{t("gate.failed")}</Banner>}
        {enviada && (
          <p role="status" className="flex items-start gap-2 type-body">
            <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
            {t("gate.sent")}
          </p>
        )}
        <Panel title={t("gate.title")}>
          <Combobox label={t("gate.unit")} options={opciones} value={unidad} onChange={setUnidad} placeholder={t("gate.unitPlaceholder")} error={errores.unidad} required />
          <Field label={t("gate.offense")} name="falta" help={t("gate.offenseHelp")} maxLength={160} error={errores.falta} required />
          <TextArea label={t("gate.description2")} name="descripcion" maxLength={1000} error={errores.descripcion} required />
          <FileField label={t("gate.photo")} name="foto" accept="image/*" cta={t("gate.photoCta")} help={t("gate.photoHelp")} />
        </Panel>
        <div>
          <Button type="submit" loading={proponer.isPending}>
            {t("gate.submit")}
          </Button>
        </div>
      </form>
      <Panel title={t("gate.mine")}>
        {(propuestas.data ?? []).length === 0 ? (
          <p className="type-body text-text-secondary">{t("gate.mineEmpty")}</p>
        ) : (
          <ul className="flex flex-col">
            {propuestas.data!.map((f) => (
              <li key={f.id} className="flex flex-wrap items-center gap-x-3 gap-y-1 border-b-2 border-divider py-3 last:border-0">
                <span className="type-body font-medium">{f.unit}</span>
                <span className="type-body flex-1">{f.offense}</span>
                <EstadoMulta status={f.status} />
                <span className="type-body-sm text-text-secondary">{fechaCorta(f.proposedAt)}</span>
              </li>
            ))}
          </ul>
        )}
      </Panel>
    </div>
  );
}
