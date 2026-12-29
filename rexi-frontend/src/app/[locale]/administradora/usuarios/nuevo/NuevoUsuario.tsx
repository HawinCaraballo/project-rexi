"use client";

import { useState, type FormEvent } from "react";
import { useTranslations } from "next-intl";
import { ShieldCheck, UserGear } from "@phosphor-icons/react";
import { PageTitle, Panel } from "@/app/_wireframes/Shell";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox, ChoiceGroup } from "@/components/ui/Choice";
import { ChoiceTile } from "@/components/ui/ChoiceTile";
import { DatosPersona } from "@/components/ui/DatosPersona";
import { ResultadoIncierto } from "@/components/ui/Estados";
import { Field, FieldNote } from "@/components/ui/Field";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { DatosAcceso } from "@/modules/staff/components/DatosAcceso";
import { useCreateStaff, useStaffComplex } from "@/modules/staff/hooks/useStaff";
import type { StaffAccess, StaffRole } from "@/modules/staff/types";

const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const CELULAR = /^(57)?\d{10}$/;
const LISTA = "/administradora/usuarios";

/** En el orden de la pantalla: el foco va al primero con error. */
const CAMPOS = ["nombre", "documento", "celular", "correo", "empresa", "autoriza"] as const;
type Campo = (typeof CAMPOS)[number];
type Errores = Partial<Record<Campo, string>>;

/** Datos de muestra para ver «error al guardar» con el formulario lleno (inventados). */
const muestra = { nombre: "Luis Negrete Hoyos", documento: "CC 1067000777", celular: "300 000 0777", correo: "luis.negrete@example.com", empresa: "Seguridad Ficticia Ltda." };

/** A8 Usuarios › Nuevo usuario: los mismos datos que un residente, más el rol. Portería lleva además su empresa y recibe usuario y PIN. */
export function NuevoUsuario({ estado, rolInicial }: { estado: string; rolInicial: StaffRole }) {
  const t = useTranslations("usuarios");
  const complexId = useStaffComplex();
  const crear = useCreateStaff(complexId);
  const [rol, setRol] = useState<StaffRole>(rolInicial);
  const [err, setErr] = useState<Errores>({});
  const [fallo, setFallo] = useState<"error" | "incierto" | null>(estado === "error" ? "error" : estado === "tiempo-agotado" ? "incierto" : null);
  const [acceso, setAcceso] = useState<StaffAccess | null>(null);
  const v = estado === "normal" ? undefined : muestra;

  function mostrar(form: HTMLFormElement, e: Errores) {
    setErr(e);
    const primero = CAMPOS.find((c) => e[c]);
    if (primero) (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
    return Boolean(primero);
  }

  function enviar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const x = (k: Campo) => String(d.get(k) ?? "").trim();
    const correo = x("correo");
    const invalido = mostrar(form, {
      nombre: x("nombre").split(/\s+/).length > 1 ? undefined : t("errors.name"),
      documento: x("documento") ? undefined : t("errors.document"),
      celular: CELULAR.test(x("celular").replace(/\D/g, "")) ? undefined : t("errors.phone"),
      correo: !correo ? t("errors.email") : CORREO.test(correo) ? undefined : t("errors.emailInvalid"),
      empresa: rol === "admin" || x("empresa") ? undefined : t("errors.company"),
      autoriza: d.get("autoriza") ? undefined : t("errors.authorized"),
    });
    if (invalido) return;
    setFallo(null);
    crear.mutate(
      { role: rol, name: x("nombre"), document: x("documento"), phone: x("celular"), email: correo, securityCompany: rol === "guard" ? x("empresa") : undefined, dataAuthorized: true },
      {
        onSuccess: (r) => {
          setAcceso(r);
          window.scrollTo({ top: 0 });
        },
        onError: (error) => {
          const campos = fieldErrors(error, { name: "nombre", document: "documento", phone: "celular", email: "correo", securityCompany: "empresa", dataAuthorized: "autoriza" });
          if (mostrar(form, campos as Errores)) return;
          // Sin respuesta no se sabe si la cuenta quedó creada: se revisa la lista antes de repetir.
          setFallo(isApiError(error) && error.status === 0 ? "incierto" : "error");
        },
      },
    );
  }

  if (acceso)
    return (
      <>
        <PageTitle title={t("created.title")} description={t(`created.${acceso.user.role}`, { name: acceso.user.fullName })} />
        <Panel title={t("access.titleFor", { name: acceso.user.fullName })}>
          <DatosAcceso acceso={acceso} />
        </Panel>
        <ActionBar>
          <ButtonLink href={LISTA}>{t("ready")}</ButtonLink>
        </ActionBar>
      </>
    );

  return (
    <>
      <PageTitle title={t("new")} description={t("form.description")} />
      <form noValidate onSubmit={enviar} className="flex flex-col gap-6">
        {fallo === "incierto" && <ResultadoIncierto revisar={t("form.checkList")} href={LISTA} etiqueta={t("form.seeUsers")} />}
        {fallo === "error" && <Banner tone="error">{t("form.failed")}</Banner>}
        <Panel title={t("cols.role")} icon={UserGear}>
          <ChoiceGroup legend={t("form.roleLegend")} required className="tablet:max-w-reading">
            <div className="grid gap-3 tablet:grid-cols-2">
              <ChoiceTile name="rol" value="admin" label={t("role.admin")} icon={UserGear} help={t("form.adminHelp")} checked={rol === "admin"} onChange={() => setRol("admin")} />
              <ChoiceTile name="rol" value="guard" label={t("role.guard")} icon={ShieldCheck} help={t("form.guardHelp")} checked={rol === "guard"} onChange={() => setRol("guard")} />
            </div>
          </ChoiceGroup>
        </Panel>
        <Panel title={t("form.data")}>
          <DatosPersona valores={v} errores={err} textos={{ nombre: t("form.name"), documento: t("form.document"), documentoAyuda: t("form.documentHelp"), celular: t("form.phone") }} />
          <Field label={t("cols.email")} name="correo" type="email" inputMode="email" autoComplete="off" defaultValue={v?.correo} help={t("form.emailHelp")} error={err.correo} required className="tablet:max-w-reading" />
          {rol === "guard" && <Field label={t("cols.company")} name="empresa" defaultValue={v?.empresa} error={err.empresa} required className="tablet:max-w-reading" />}
          <div className="flex flex-col">
            <Checkbox
              name="autoriza"
              id="autoriza"
              label={t("form.authorized")}
              help={t("form.authorizedHelp")}
              defaultChecked={Boolean(v)}
              aria-invalid={Boolean(err.autoriza)}
              aria-describedby={err.autoriza ? "autoriza-help autoriza-error" : "autoriza-help"}
              required
            />
            <FieldNote id="autoriza-error" error={err.autoriza} />
          </div>
        </Panel>
        {fallo !== "incierto" && (
          <ActionBar note={t(rol === "guard" ? "form.noteGuard" : "form.noteAdmin")}>
            <Button type="submit" loading={crear.isPending} disabled={!complexId}>{fallo ? t("retry") : t("form.create")}</Button>
            <ButtonLink href={LISTA} variant="ghost">{t("cancel")}</ButtonLink>
          </ActionBar>
        )}
      </form>
    </>
  );
}
