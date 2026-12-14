"use client";

import { iconoDeTipoPqrs } from "@/components/ui/iconos";
import { ChoiceTile } from "@/components/ui/ChoiceTile";
import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { FieldNote, Select, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Panel } from "../../../_wireframes/Shell";
import { ayudaTipo, textoCategoria, textoTipo, type Categoria, type Pqrs, type TipoPqrs } from "../datos";

export function NuevaPqrs({ estado, anterior }: { estado: string; anterior?: Pqrs }) {
  const router = useRouter();
  const [tipo, setTipo] = useState<TipoPqrs | null>(anterior?.tipo ?? null);
  const [err, setErr] = useState<{ tipo?: string; categoria?: string; texto?: string }>({});
  const [enviando, setEnviando] = useState(false);
  const [fallo, setFallo] = useState(estado === "error");

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const next = {
      tipo: tipo ? undefined : "Elige el tipo",
      categoria: d.get("categoria") ? undefined : "Elige la categoría",
      texto: String(d.get("texto") ?? "").trim().length >= 12 ? undefined : "Cuenta qué pasa, con al menos una frase",
    };
    setErr(next);
    const primero = (["tipo", "categoria", "texto"] as const).find((k) => next[k]);
    if (primero) {
      (primero === "tipo" ? document.querySelector<HTMLElement>("input[name=tipo]") : (e.currentTarget.elements.namedItem(primero) as HTMLElement))?.focus();
      return;
    }
    setEnviando(true);
    setTimeout(() => {
      setFallo(false);
      router.push("/residente/pqrs?hecho=radicada");
    }, 800);
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {fallo && <Banner tone="error">No pudimos radicar la PQRS. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.</Banner>}
      {anterior && <Banner tone="info">Queda enlazada a la {anterior.numero}, que ya se reabrió una vez.</Banner>}
      <Panel title="Qué es">
        <fieldset className="grid grid-cols-1 gap-2 tablet:grid-cols-2" aria-describedby={err.tipo ? "tipo-error" : undefined}>
          <legend className="sr-only">Tipo</legend>
          {(Object.keys(textoTipo) as TipoPqrs[]).map((t) => (
            <ChoiceTile key={t} name="tipo" value={t} label={textoTipo[t]} help={ayudaTipo[t]} icon={iconoDeTipoPqrs(t)} checked={tipo === t} onChange={() => {
              setTipo(t);
              setErr((x) => ({ ...x, tipo: undefined }));
            }} />
          ))}
        </fieldset>
        <FieldNote id="tipo-error" error={err.tipo} />
        <Select label="Categoría" name="categoria" defaultValue={anterior?.categoria ?? ""} error={err.categoria} required className="tablet:max-w-filter">
          <option value="" disabled>
            Elige una
          </option>
          {(Object.keys(textoCategoria) as Categoria[]).map((c) => (
            <option key={c} value={c}>
              {textoCategoria[c]}
            </option>
          ))}
        </Select>
      </Panel>
      <Panel title="Qué pasa">
        <TextArea label="Cuéntalo" name="texto" rows={5} maxLength={1000} help="Dónde, desde cuándo y qué esperas que se haga" error={err.texto} required />
        <FileField label="Foto" name="foto" accept="image/*" help="Opcional" />
      </Panel>
      <ActionBar note="Solo la ven tú y la administración. Queda a nombre de tu unidad.">
        <Button type="submit" loading={enviando}>
          {fallo ? "Reintentar" : "Radicar"}
        </Button>
        <ButtonLink href="/residente/pqrs" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
