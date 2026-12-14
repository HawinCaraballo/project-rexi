"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { AHORA, unidades } from "@/data";
import { actualizarDemo, idDemo } from "@/lib/demo/store";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox, Radio } from "@/components/ui/Choice";
import { Combobox } from "@/components/ui/Combobox";
import { Field } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Panel } from "../../../_wireframes/Shell";
import { SinConexion } from "@/components/ui/Estados";
import { textoTipo, type Encomienda, type TipoEncomienda } from "../datos";

const opcionesUnidad = unidades.map((u) => ({ value: u.id, label: u.id }));

export function NuevaEncomienda({ estado }: { estado: string }) {
  const router = useRouter();
  const [unidad, setUnidad] = useState<string | null>(estado === "error" ? "A-203" : null);
  const [sinUnidad, setSinUnidad] = useState(false);
  const [err, setErr] = useState<{ unidad?: string; destinatario?: string }>({});
  const [enviando, setEnviando] = useState(false);
  const [fallo, setFallo] = useState(estado === "error");

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const next = {
      unidad: sinUnidad || unidad ? undefined : "Elige la unidad o marca que no se sabe",
      destinatario: !sinUnidad || String(d.get("destinatario") ?? "").trim() ? undefined : "Escribe a quién va dirigida",
    };
    setErr(next);
    if (next.unidad) {
      document.getElementById("unidad-campo")?.querySelector("input")?.focus();
      return;
    }
    if (next.destinatario) {
      (e.currentTarget.elements.namedItem("destinatario") as HTMLElement).focus();
      return;
    }
    setEnviando(true);
    const remitente = String(d.get("remitente") ?? "").trim();
    const nueva: Encomienda = {
      id: idDemo("enc"),
      unidadId: sinUnidad ? null : unidad,
      tipo: (d.get("tipo") as TipoEncomienda | null) ?? "paquete",
      ...(remitente && { remitente }),
      ...(sinUnidad && { destinatario: String(d.get("destinatario") ?? "").trim() }),
      llego: AHORA,
    };
    setTimeout(() => {
      // Sin conexión queda en cola en este equipo: no entra al almacén de la demo.
      if (estado !== "sin-conexion") actualizarDemo((x) => ({ ...x, encomiendas: [nueva, ...x.encomiendas] }));
      setFallo(false);
      // E5: sin conexión se guarda en este equipo y se envía al volver internet.
      router.push(`/porteria/encomiendas?registrada=${estado === "sin-conexion" ? "cola" : sinUnidad ? "sin-unidad" : "unidad"}`);
    }, 800);
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {estado === "sin-conexion" && <SinConexion>La llegada se guarda en este equipo y el aviso al residente sale cuando vuelva internet.</SinConexion>}
      {fallo && <Banner tone="error">No pudimos registrar la llegada. Revisa la conexión y vuelve a intentarlo. Lo que escribiste sigue aquí.</Banner>}
      <Panel title="Para quién">
        <div id="unidad-campo" className="flex flex-col gap-2">
          {!sinUnidad && <Combobox label="Unidad" options={opcionesUnidad} value={unidad} onChange={setUnidad} placeholder="Escribe la unidad, como A-101" error={err.unidad} required />}
          <Checkbox
            label="No se sabe la unidad"
            checked={sinUnidad}
            onChange={(e) => {
              setSinUnidad(e.target.checked);
              setErr({});
            }}
            help="Queda en «Sin unidad» para resolverla después."
          />
        </div>
        {sinUnidad && <Field label="A quién va dirigida" name="destinatario" help="Como aparece en el paquete" error={err.destinatario} required />}
      </Panel>
      <Panel title="Qué llegó">
        <fieldset className="flex flex-col">
          <legend className="mb-2 type-label">Tipo</legend>
          {(Object.keys(textoTipo) as TipoEncomienda[]).map((t, i) => (
            <Radio key={t} name="tipo" value={t} label={textoTipo[t]} defaultChecked={i === 0} />
          ))}
        </fieldset>
        <Field label="Empresa o remitente" name="remitente" help="Opcional" />
        <FileField label="Foto" name="foto" accept="image/*" cta="Tomar o elegir foto" help="Opcional. Ayuda si llega dañada." />
      </Panel>
      <ActionBar note={sinUnidad ? "Sin unidad no se avisa a nadie todavía." : estado === "sin-conexion" ? "Queda en cola en este equipo." : "Le avisamos al residente con su código de retiro."}>
        <Button type="submit" loading={enviando}>
          {fallo ? "Reintentar" : "Registrar llegada"}
        </Button>
        <ButtonLink href="/porteria/encomiendas" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
