"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { AHORA, residentes, type Residente } from "@/data";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Field } from "@/components/ui/Field";
import { fechaConAnio } from "@/lib/fechas";
import { SinAccesoRol } from "../../rol";
import { hogarDe } from "../hogar";
import { Panel } from "../../../_wireframes/Shell";
import { primerNombre } from "../../../administradora/residentes/datos";

type Campo = "nombre" | "documento" | "correo" | "inicio" | "fin";
type Errores = Partial<Record<Campo, string>>;

const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const HOY = AHORA.slice(0, 10);

/** Datos de muestra para ver «error al guardar» con el formulario lleno (inventados). */
const muestra = { nombre: "Mónica Patricia Arrieta", documento: "CC 9900000500", correo: "monica.patricia@example.com", inicio: "2026-12-15", fin: "2027-12-14" };

export function InvitarArrendatario({ estado }: { estado: string }) {
  const router = useRouter();
  const v = estado === "error" ? muestra : undefined;
  const [err, setErr] = useState<Errores>({});
  const [enviando, setEnviando] = useState(false);
  const [existente, setExistente] = useState<Residente | undefined>();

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
    if (primero) return (e.currentTarget.elements.namedItem(primero) as HTMLElement | null)?.focus();
    setEnviando(true);
    setTimeout(() => router.push(`/residente/hogar?escenario=arrienda&invitado=${encodeURIComponent(primerNombre(t("nombre")))}`), 800);
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {estado === "error" && <Banner tone="error">No pudimos enviar la invitación. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.</Banner>}
      <Panel title="Arrendatario">
        <Field label="Nombre completo" name="nombre" defaultValue={v?.nombre} autoComplete="off" error={err.nombre} required />
        <Field label="Documento" name="documento" defaultValue={v?.documento} help="Con el tipo, como CC 1234567890" error={err.documento} required />
        <Field label="Correo" name="correo" type="email" inputMode="email" defaultValue={v?.correo} help="Le llega la invitación para activar su cuenta." error={err.correo} required onBlur={(e) => setExistente(residentes.find((r) => r.correo === e.target.value.trim().toLowerCase()))} />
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
          {estado === "error" ? "Reintentar" : "Invitar arrendatario"}
        </Button>
        <ButtonLink href="/residente/hogar?escenario=arrienda" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
