"use client";

import { useState, type FormEvent } from "react";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox } from "@/components/ui/Choice";
import { Field, FieldNote } from "@/components/ui/Field";
import { ResultadoIncierto } from "@/components/ui/Estados";
import { Panel } from "../../../_wireframes/Shell";
import { PIN_TEMPORAL, usuarioDe, vigilantes } from "../datos";

type Campo = "nombre" | "documento" | "celular" | "empresa" | "autoriza";
type Errores = Partial<Record<Campo, string>>;

/** Datos de muestra para ver «error al guardar» con el formulario lleno (inventados). */
const muestra = { nombre: "Luis Negrete Hoyos", documento: "1.067.000.777", celular: "300 000 0777", empresa: "Seguridad Ficticia Ltda." };

const soloDigitos = (s: string) => s.replace(/\D/g, "");

export function NuevoVigilante({ estado }: { estado: string }) {
  // E2: crear vigilante no se repite a ciegas (duplicaría el usuario). Se revisa la lista antes.
  const incierto = estado === "tiempo-agotado";
  const v = estado === "error" || incierto ? muestra : undefined;
  const [err, setErr] = useState<Errores>({});
  const [enviando, setEnviando] = useState(false);
  const [fallo, setFallo] = useState(estado === "error");
  const [creado, setCreado] = useState<{ nombre: string; usuario: string } | null>(null);

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const repetido = vigilantes.find((x) => x.estado !== "dado_de_baja" && soloDigitos(x.documento) === soloDigitos(t("documento")));
    const next: Errores = {
      nombre: t("nombre").split(/\s+/).length > 1 ? undefined : "Escribe el nombre y el apellido",
      documento: !t("documento") ? "Escribe el documento" : repetido ? `Ya es vigilante: ${repetido.nombre}` : undefined,
      celular: soloDigitos(t("celular")).length === 10 ? undefined : "Escribe el celular de 10 dígitos",
      empresa: t("empresa") ? undefined : "Escribe la empresa de seguridad",
      autoriza: d.get("autoriza") ? undefined : "Confirma que el vigilante autorizó",
    };
    setErr(next);
    const primero = (Object.keys(next) as Campo[]).find((k) => next[k]);
    if (primero) {
      (e.currentTarget.elements.namedItem(primero) as HTMLElement | null)?.focus();
      return;
    }
    setEnviando(true);
    setTimeout(() => {
      setEnviando(false);
      setFallo(false);
      const base = usuarioDe(t("nombre"));
      const usado = vigilantes.some((x) => x.usuario === base);
      setCreado({ nombre: t("nombre"), usuario: usado ? `${base}2` : base });
    }, 800);
  }

  if (creado)
    return (
      <>
        <Panel title={`Usuario de ${creado.nombre}`}>
          <dl className="grid grid-cols-2 gap-4">
            <div className="flex flex-col gap-1">
              <dt className="type-caption text-text-tertiary">Usuario</dt>
              <dd className="type-title-2">{creado.usuario}</dd>
            </div>
            <div className="flex flex-col gap-1">
              <dt className="type-caption text-text-tertiary">PIN temporal</dt>
              <dd className="type-title-2 tabular-nums tracking-code">{PIN_TEMPORAL}</dd>
            </div>
          </dl>
          <p className="type-body">Entrégaselos en persona. En su primer ingreso en la caseta cambia el PIN por uno propio.</p>
          <p className="type-body-sm text-text-secondary">No lo envíes por chat ni por correo. Si lo olvida, lo restableces desde Portería.</p>
        </Panel>
        <ActionBar>
          <ButtonLink href="/administradora/porteria?creado=1">Listo</ButtonLink>
        </ActionBar>
      </>
    );

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {incierto && <ResultadoIncierto revisar="la lista de vigilantes" href="/administradora/porteria" etiqueta="Ver vigilantes" />}
      {fallo && <Banner tone="error">No pudimos crear al vigilante. Revisa la conexión y vuelve a intentarlo. Lo que escribiste sigue aquí.</Banner>}
      <Panel title="Datos del vigilante">
        {/* C11: campos en el ancho de lectura; documento y celular en pareja. */}
        <Field label="Nombre completo" name="nombre" defaultValue={v?.nombre} autoComplete="off" error={err.nombre} required className="tablet:max-w-reading" />
        <div className="grid gap-6 tablet:max-w-reading tablet:grid-cols-2 tablet:items-start">
          <Field label="Documento" name="documento" defaultValue={v?.documento} inputMode="numeric" error={err.documento} required />
          <Field label="Celular" name="celular" type="tel" inputMode="tel" defaultValue={v?.celular} help="Para llamarlo si hace falta. No se usa para ingresar." error={err.celular} required />
        </div>
        <Field label="Empresa de seguridad" name="empresa" defaultValue={v?.empresa} error={err.empresa} required className="tablet:max-w-reading" />
        <div className="flex flex-col">
          <Checkbox
            name="autoriza"
            id="autoriza"
            label="El vigilante autorizó el uso de sus datos"
            help="Solo para el control de portería: saber quién registró cada entrada y llamarlo si hace falta."
            defaultChecked={Boolean(v)}
            aria-invalid={Boolean(err.autoriza)}
          />
          <FieldNote id="autoriza-error" error={err.autoriza} />
        </div>
      </Panel>
      {!incierto && (
      <ActionBar note="Al guardar te mostramos el usuario y un PIN temporal.">
        <Button type="submit" loading={enviando}>
          {fallo ? "Reintentar" : "Crear vigilante"}
        </Button>
        <ButtonLink href="/administradora/porteria" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
      )}
    </form>
  );
}
