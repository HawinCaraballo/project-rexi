"use client";

import { useState, type FormEvent } from "react";
import { iconoDeTipoPqrs } from "@/components/ui/iconos";
import { ChoiceTile } from "@/components/ui/ChoiceTile";
import { useRouter } from "@/i18n/navigation";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { FieldNote, Select, TextArea } from "@/components/ui/Field";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useFilePqrs, useMyPqrs } from "@/modules/pqrs/hooks/usePqrs";
import {
  categoriaApi,
  categoriaDe,
  tipoApi,
  tipoDe,
} from "@/modules/pqrs/types";
import {
  ayudaTipo,
  textoCategoria,
  textoTipo,
  type Categoria,
  type TipoPqrs,
} from "../datos";

type Campo = "tipo" | "categoria" | "texto";
const campos: Record<string, Campo> = {
  type: "tipo",
  category: "categoria",
  text: "texto",
};

/** C5 Nueva PQRS con la API (CU-1.08.05). Con «enlazada», queda enlazada a una que ya se reabrió. */
export function NuevaPqrsApi({ enlazada }: { enlazada?: string }) {
  const router = useRouter();
  const listo = useRequireSession();
  const anterior = useMyPqrs(listo && enlazada ? enlazada : null).data;
  const radicar = useFilePqrs();
  const [tipo, setTipo] = useState<TipoPqrs | null>(null);
  const [err, setErr] = useState<Partial<Record<Campo, string>>>({});
  const [fallo, setFallo] = useState<string>();
  const tipoInicial = anterior ? tipoDe[anterior.type] : null;
  const tipoElegido = tipo ?? tipoInicial;

  function enfocar(form: HTMLFormElement, campo: Campo) {
    (campo === "tipo"
      ? document.querySelector<HTMLElement>("input[name=tipo]")
      : (form.elements.namedItem(campo) as HTMLElement | null)
    )?.focus();
  }

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const categoria = String(d.get("categoria") ?? "") as Categoria | "";
    const texto = String(d.get("texto") ?? "").trim();
    const next: Partial<Record<Campo, string>> = {
      tipo: tipoElegido ? undefined : "Elige el tipo",
      categoria: categoria ? undefined : "Elige la categoría",
      texto:
        texto.length >= 12
          ? undefined
          : "Cuenta qué pasa, con al menos una frase",
    };
    setErr(next);
    const primero = (["tipo", "categoria", "texto"] as const).find(
      (k) => next[k],
    );
    if (primero) return enfocar(form, primero);
    setFallo(undefined);
    radicar.mutate(
      {
        type: tipoApi[tipoElegido!],
        category: categoriaApi[categoria as Categoria],
        text: texto,
        linkedToId: anterior?.id,
      },
      {
        onSuccess: (r) =>
          router.push(
            `/residente/pqrs?hecho=radicada&numero=${encodeURIComponent(r.number)}&vence=${r.due}`,
          ),
        onError: (error) => {
          const porCampo = fieldErrors(error, campos);
          if (Object.keys(porCampo).length) {
            setErr(porCampo);
            const k = (["tipo", "categoria", "texto"] as const).find(
              (c) => porCampo[c],
            );
            if (k) enfocar(form, k);
            return;
          }
          setFallo(
            isApiError(error) && error.status === 403
              ? "Solo quien vive en la unidad crea PQRS."
              : "No pudimos radicar la PQRS. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.",
          );
        },
      },
    );
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {fallo && <Banner tone="error">{fallo}</Banner>}
      {anterior && (
        <Banner tone="info">
          Queda enlazada a la {anterior.number}, que ya se reabrió una vez.
        </Banner>
      )}
      <Panel title="Qué es">
        <fieldset
          className="grid grid-cols-1 gap-2 tablet:grid-cols-2"
          aria-describedby={err.tipo ? "tipo-error" : undefined}
        >
          <legend className="sr-only">Tipo</legend>
          {(Object.keys(textoTipo) as TipoPqrs[]).map((t) => (
            <ChoiceTile
              key={t}
              name="tipo"
              value={t}
              label={textoTipo[t]}
              help={ayudaTipo[t]}
              icon={iconoDeTipoPqrs(t)}
              checked={tipoElegido === t}
              onChange={() => {
                setTipo(t);
                setErr((x) => ({ ...x, tipo: undefined }));
              }}
            />
          ))}
        </fieldset>
        <FieldNote id="tipo-error" error={err.tipo} />
        <Select
          key={anterior?.id ?? "nueva"}
          label="Categoría"
          name="categoria"
          defaultValue={anterior ? categoriaDe[anterior.category] : ""}
          error={err.categoria}
          required
          className="tablet:max-w-filter"
        >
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
        <TextArea
          label="Cuéntalo"
          name="texto"
          rows={5}
          maxLength={1000}
          help="Dónde, desde cuándo y qué esperas que se haga"
          error={err.texto}
          required
        />
      </Panel>
      <ActionBar note="Solo la ven tú y la administración. Queda a nombre de tu unidad.">
        <Button type="submit" loading={radicar.isPending}>
          {fallo ? "Reintentar" : "Radicar"}
        </Button>
        <ButtonLink href="/residente/pqrs" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
