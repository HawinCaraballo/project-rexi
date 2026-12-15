"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { AHORA, residentes, type Residente } from "@/data";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Field } from "@/components/ui/Field";
import { fechaConAnio } from "@/lib/fechas";
import { SinAccesoRol } from "../../rol";
import { hogarDe } from "../hogar";
import { Panel } from "@/app/_wireframes/Shell";
import { primerNombre } from "../../../administradora/residentes/datos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { InvitarArrendatarioApi } from "./InvitarArrendatarioApi";

/** Con la API: invitar devuelve los errores por campo, "error" si falló, o nada si salió bien. */
export interface ApiInvitar {
  invitar: (datos: Record<Campo, string>) => Promise<Errores | "error" | undefined>;
  tieneCuenta: (correo: string) => Promise<boolean>;
}

export type Campo = "nombre" | "documento" | "correo" | "inicio" | "fin";
export type Errores = Partial<Record<Campo, string>>;

const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
// Con la API, el día de hoy en Bogotá; en la demo, el día fijo de los datos de ejemplo.
const HOY = USE_DEMO_DATA ? AHORA.slice(0, 10) : new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" });

/** Datos de muestra para ver «error al guardar» con el formulario lleno (inventados). */
const muestra = { nombre: "Mónica Patricia Arrieta", documento: "CC 9900000500", correo: "monica.patricia@example.com", inicio: "2026-12-15", fin: "2027-12-14" };

export function InvitarArrendatario({ estado, unidad }: { estado: string; unidad?: string }) {
  if (!USE_DEMO_DATA) return <InvitarArrendatarioApi unidad={unidad} />;
  return <FormularioArrendatario estado={estado} />;
}

export function FormularioArrendatario({ estado, api, volver = "/residente/hogar?escenario=arrienda" }: { estado: string; api?: ApiInvitar; volver?: string }) {
  const router = useRouter();
  const v = estado === "error" ? muestra : undefined;
  const [err, setErr] = useState<Errores>({});
  const [enviando, setEnviando] = useState(false);
  const [existente, setExistente] = useState<Residente | boolean | undefined>();
  const [fallo, setFallo] = useState(estado === "error");

  // E6: invitar o retirar arrendatarios es solo del propietario (F6).
  if (estado === "arrendatario") return <SinAccesoRol titulo="Solo el propietario invita arrendatarios" descripcion="Tu cuenta de arrendatario usa la unidad mientras dure tu contrato." volver="/residente/inicio?escenario=arrendatario" />;
  // Supuesto: una unidad tiene un solo arrendatario vigente. Para invitar a otro, primero se retira el actual.
  if (estado === "vigente") {
    const actual = hogarDe("arrienda").arrendatario!;
    return (
      <Banner tone="info" action={<ButtonLink href="/residente/hogar?escenario=arrienda" size="sm" variant="secondary">Ir a Mi hogar</ButtonLink>}>
        Tu unidad ya tiene arrendatario: {actual.nombre}, hasta el {fechaConAnio(actual.finContrato)}. Para invitar a otro, primero retíralo en Mi hogar.
      </Banner>
    );
  }

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const t = (k: Campo) => String(d.get(k) ?? "").trim();
    const next: Errores = {
      nombre: t("nombre") ? undefined : "Escribe el nombre completo",
      documento: t("documento") ? undefined : "Escribe el documento",
      correo: !t("correo") ? "Escribe el correo" : !CORREO.test(t("correo")) ? "Revisa el correo. Le falta algo, como nombre@correo.com" : undefined,
      inicio: t("inicio") ? undefined : "Elige el inicio del contrato",
      fin: !t("fin") ? "Elige el fin del contrato" : t("inicio") && t("fin") <= t("inicio") ? "El fin tiene que ser después del inicio" : t("fin") <= HOY ? "El fin tiene que ser después de hoy" : undefined,
    };
    setErr(next);
    const primero = (Object.keys(next) as Campo[]).find((k) => next[k]);
    const form = e.currentTarget;
    if (primero) return (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
    setEnviando(true);
    const destino = `${volver}${volver.includes("?") ? "&" : "?"}invitado=${encodeURIComponent(primerNombre(t("nombre")))}`;
    if (!api) return void setTimeout(() => router.push(destino), 800);
    setFallo(false);
    void api.invitar({ nombre: t("nombre"), documento: t("documento"), correo: t("correo"), inicio: t("inicio"), fin: t("fin") }).then((r) => {
      if (!r) return router.push(destino);
      setEnviando(false);
      if (r === "error") return setFallo(true);
      setErr(r);
      const campo = (Object.keys(r) as Campo[]).find((k) => r[k]);
      if (campo) (form.elements.namedItem(campo) as HTMLElement | null)?.focus();
    });
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {fallo && <Banner tone="error">No pudimos enviar la invitación. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.</Banner>}
      <Panel title="Arrendatario">
        <Field label="Nombre completo" name="nombre" defaultValue={v?.nombre} autoComplete="off" error={err.nombre} required />
        <Field label="Documento" name="documento" defaultValue={v?.documento} help="Con el tipo, como CC 1234567890" error={err.documento} required />
        <Field label="Correo" name="correo" type="email" inputMode="email" defaultValue={v?.correo} help="Le llega la invitación para activar su cuenta." error={err.correo} required onBlur={(e) => {
            const correo = e.target.value.trim().toLowerCase();
            if (!api) return setExistente(residentes.find((r) => r.correo === correo));
            if (!CORREO.test(correo)) return setExistente(undefined);
            void api.tieneCuenta(correo).then(setExistente, () => setExistente(undefined));
          }} />
        {existente && <Banner tone="info" live>Ya tiene cuenta en el conjunto. Tu unidad se agrega a esa misma cuenta.</Banner>}
      </Panel>
      <Panel title="Contrato">
        <div className="grid gap-4 tablet:grid-cols-2">
          <Field label="Inicio" name="inicio" type="date" defaultValue={v?.inicio} error={err.inicio} required />
          <Field label="Fin" name="fin" type="date" defaultValue={v?.fin} min={HOY} help="Te avisamos 7 días antes." error={err.fin} required />
        </div>
      </Panel>
      <ActionBar note="Tiene acceso de inmediato. La administración lo ve y puede revocarlo.">
        <Button type="submit" loading={enviando}>
          {fallo ? "Reintentar" : "Invitar arrendatario"}
        </Button>
        <ButtonLink href={volver} variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
