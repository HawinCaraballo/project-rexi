"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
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
import { Panel } from "@/app/_wireframes/Shell";
import { SinConexion } from "@/components/ui/Estados";
import { USE_DEMO_DATA } from "@/lib/constants";
import { fieldErrors } from "@/lib/apiErrors";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useGateUnits } from "@/modules/gate/hooks/useGate";
import { useRegisterParcel } from "@/modules/parcels/hooks/useParcels";
import { TIPO_A_KIND } from "@/modules/parcels/types";
import { textoTipo, type Encomienda, type TipoEncomienda } from "../datos";

const opcionesUnidad = unidades.map((u) => ({ value: u.id, label: u.id }));

export function NuevaEncomienda({ estado }: { estado: string }) {
  const router = useRouter();
  // Con la API: las unidades del conjunto del vigilante y el registro real (multipart, con la foto si la tomó).
  const listo = useRequireSession();
  const unidadesApi = useGateUnits(!USE_DEMO_DATA && listo);
  const registrar = useRegisterParcel();
  const opciones = USE_DEMO_DATA ? opcionesUnidad : (unidadesApi.data ?? []).map((u) => ({ value: u.id, label: u.label }));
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
    if (!USE_DEMO_DATA) {
      const form = new FormData();
      if (!sinUnidad && unidad) form.set("unitId", unidad);
      if (sinUnidad) form.set("recipient", String(d.get("destinatario") ?? "").trim());
      form.set("kind", TIPO_A_KIND[(d.get("tipo") as TipoEncomienda | null) ?? "paquete"]);
      const de = String(d.get("remitente") ?? "").trim();
      if (de) form.set("sender", de);
      const foto = d.get("foto");
      if (foto instanceof File && foto.size > 0) form.set("photo", foto);
      registrar.mutate(form, {
        onSuccess: () => router.push(`/porteria/encomiendas?registrada=${sinUnidad ? "sin-unidad" : "unidad"}`),
        onError: (error) => {
          const campos = fieldErrors(error, { unitId: "unidad", recipient: "destinatario" } as const);
          if (campos.unidad || campos.destinatario) setErr(campos);
          else setFallo(true);
        },
      });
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
          {!sinUnidad && <Combobox label="Unidad" options={opciones} value={unidad} onChange={setUnidad} placeholder="Escribe la unidad, como A-101" error={err.unidad} required />}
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
        <Button type="submit" loading={enviando || registrar.isPending}>
          {fallo ? "Reintentar" : "Registrar llegada"}
        </Button>
        <ButtonLink href="/porteria/encomiendas" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
