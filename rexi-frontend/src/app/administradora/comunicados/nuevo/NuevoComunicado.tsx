"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { X } from "@phosphor-icons/react";
import { AHORA, torres, unidades } from "@/data";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox, Radio } from "@/components/ui/Choice";
import { Combobox } from "@/components/ui/Combobox";
import { Field, FieldNote, Select, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Skeleton } from "@/components/ui/DataTable";
import { ResultadoIncierto } from "@/components/ui/Estados";
import { HOY } from "../../../residente/reservas/datos";
import { Panel } from "../../../_wireframes/Shell";
import { alcance, type Audiencia, type Comunicado, type Rol } from "../datos";

type Tipo = Audiencia["tipo"];
const horas = Array.from({ length: 15 }, (_, i) => i + 6);
const HORA_ACTUAL = Number(AHORA.slice(11, 13));
const textoHora = (h: number) => `${String(h).padStart(2, "0")}:00`;

/** Supuesto: el adjunto es PDF, JPG o PNG de hasta 10 MB. Los límites los confirma ingeniería. */
const TIPOS_ADJUNTO = ["application/pdf", "image/jpeg", "image/png"];
const MAX_ADJUNTO = 10 * 1024 * 1024;
const ERROR_ADJUNTO = "Ese archivo no sirve. Sube un PDF, JPG o PNG de hasta 10 MB";

/** Datos de muestra (inventados) para ver el tiempo agotado con el formulario lleno. */
const muestra = { titulo: "Fumigación de zonas comunes", texto: "El Sábado 19 de Diciembre fumigamos las zonas comunes de 8:00 a 12:00. Eviten el paso por los pasillos durante ese horario." };

export function NuevoComunicado({ base, estado }: { base?: Comunicado; estado: string }) {
  const router = useRouter();
  const a = base?.audiencia;
  const [tipo, setTipo] = useState<Tipo>(a?.tipo ?? (estado === "audiencia-vacia" ? "unidades" : "conjunto"));
  const [misTorres, setMisTorres] = useState<string[]>(a?.tipo === "torres" ? a.torres : []);
  const [misUnidades, setMisUnidades] = useState<string[]>(a?.tipo === "unidades" ? a.unidades : estado === "audiencia-vacia" ? ["B-503"] : []);
  const [rol, setRol] = useState<Rol>(a?.rol ?? (estado === "audiencia-vacia" ? "arrendatario" : "todos"));
  const [importante, setImportante] = useState(Boolean(base?.importanteHasta));
  const [cuando, setCuando] = useState<"ahora" | "programar">(base?.estado === "programado" ? "programar" : "ahora");
  const [err, setErr] = useState<Record<string, string | undefined>>({});
  const [enviando, setEnviando] = useState(false);
  const [fallo, setFallo] = useState(estado === "error");
  const [errAdjunto, setErrAdjunto] = useState<string | undefined>(estado === "adjunto-invalido" ? ERROR_ADJUNTO : undefined);
  // E2: publicar no se repite a ciegas (llegaría dos veces). Se revisa la lista antes.
  const incierto = estado === "tiempo-agotado";
  const v = incierto && !base ? muestra : undefined;

  const audiencia: Audiencia = tipo === "torres" ? { tipo, torres: misTorres, rol } : tipo === "unidades" ? { tipo, unidades: misUnidades, rol } : { tipo, rol };
  const eligio = tipo === "conjunto" || (tipo === "torres" ? misTorres.length > 0 : misUnidades.length > 0);
  const { alcanzados, noAlcanzados } = alcance(audiencia);
  const editando = Boolean(base);

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const next: Record<string, string | undefined> = {
      titulo: t("titulo") ? undefined : "Escribe el título",
      adjunto: errAdjunto,
      texto: t("texto") ? undefined : "Escribe el comunicado",
      audiencia: !eligio ? (tipo === "torres" ? "Elige al menos una torre" : "Agrega al menos una unidad") : alcanzados.length === 0 ? "Nadie lo va a recibir. Cambia la audiencia." : undefined,
      hasta: !importante
        ? undefined
        : !t("hasta")
          ? "Elige hasta cuándo queda fijo"
          : t("hasta") < (cuando === "programar" && t("dia") ? t("dia") : HOY)
            ? "Debe ser el día de publicación o después"
            : undefined,
      dia:
        cuando !== "programar"
          ? undefined
          : !t("dia")
            ? "Elige el día"
            : t("dia") < HOY || (t("dia") === HOY && Number(t("hora")) <= HORA_ACTUAL)
              ? "Elige una fecha y hora futuras"
              : undefined,
    };
    setErr(next);
    const primero = ["titulo", "texto", "adjunto", "audiencia", "hasta", "dia"].find((k) => next[k]);
    if (primero) {
      const el = primero === "audiencia" ? document.querySelector<HTMLElement>("#audiencia input:checked") : (e.currentTarget.elements.namedItem(primero) as HTMLElement | null);
      el?.focus();
      return;
    }
    setEnviando(true);
    setTimeout(() => {
      setFallo(false);
      router.push(`/administradora/comunicados?hecho=${editando ? (base?.estado === "programado" ? "programado-editado" : "editado") : cuando === "ahora" ? "publicado" : "programado"}`);
    }, 800);
  }

  if (estado === "cargando" && editando)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando el comunicado</span>
        <Skeleton className="h-96 w-full rounded-lg" />
        <Skeleton className="h-40 w-full rounded-lg" />
      </div>
    );

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {incierto && <ResultadoIncierto revisar="la lista de comunicados" href="/administradora/comunicados" etiqueta="Ver comunicados" />}
      {fallo && <Banner tone="error">No pudimos {editando ? "guardar los cambios" : "publicar el comunicado"}. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.</Banner>}
      {editando && base?.estado === "publicado" && <Banner tone="info">Los residentes lo verán con la marca «Editado».</Banner>}

      <Panel title="Comunicado">
        <Field label="Título" name="titulo" defaultValue={base?.titulo ?? v?.titulo} maxLength={80} error={err.titulo} required className="tablet:max-w-reading" />
        <TextArea label="Texto" name="texto" defaultValue={base?.texto ?? v?.texto} rows={6} maxLength={1200} error={err.texto} required className="tablet:max-w-reading" />
        <div className="tablet:max-w-reading">
          <FileField
            label="Adjunto"
            name="adjunto"
            accept="application/pdf,image/jpeg,image/png"
            help="Opcional. PDF, JPG o PNG de hasta 10 MB"
            error={errAdjunto}
            onFile={(f) => setErrAdjunto(f && (!TIPOS_ADJUNTO.includes(f.type) || f.size > MAX_ADJUNTO) ? ERROR_ADJUNTO : undefined)}
          />
        </div>
        <div className="flex flex-col gap-2">
          <Checkbox label="Importante" checked={importante} onChange={(e) => setImportante(e.target.checked)} help="Queda fijo arriba en el Inicio de los residentes." />
          {importante && <Field label="Fijo hasta" name="hasta" type="date" min={HOY} defaultValue={base?.importanteHasta} error={err.hasta} required className="tablet:max-w-filter" />}
        </div>
      </Panel>

      <Panel title="Para quién">
        <fieldset id="audiencia" className="flex flex-col" aria-describedby={err.audiencia ? "audiencia-error" : undefined}>
          <legend className="sr-only">Audiencia</legend>
          {(
            [
              ["conjunto", "Todo el conjunto"],
              ["torres", "Torres"],
              ["unidades", "Unidades"],
            ] as const
          ).map(([v, l]) => (
            <Radio key={v} name="tipo" value={v} label={l} checked={tipo === v} onChange={() => setTipo(v)} />
          ))}
        </fieldset>
        {tipo === "torres" && (
          <fieldset className="flex flex-col">
            <legend className="mb-2 type-label">Cuáles torres</legend>
            {torres.map((t) => (
              <Checkbox key={t.id} label={t.nombre} checked={misTorres.includes(t.id)} onChange={(e) => setMisTorres((l) => (e.target.checked ? [...l, t.id] : l.filter((x) => x !== t.id)))} />
            ))}
          </fieldset>
        )}
        {tipo === "unidades" && (
          <div className="flex flex-col gap-2">
            <Combobox
              label="Agregar unidad"
              options={unidades.filter((u) => !misUnidades.includes(u.id)).map((u) => ({ value: u.id, label: u.id }))}
              value={null}
              onChange={(v) => setMisUnidades((l) => [...l, v])}
              className="tablet:max-w-filter"
            />
            {misUnidades.length > 0 && (
              <ul aria-label="Unidades elegidas" className="flex flex-wrap gap-2">
                {misUnidades.map((u) => (
                  <li key={u}>
                    <button
                      type="button"
                      onClick={() => setMisUnidades((l) => l.filter((x) => x !== u))}
                      className="inline-flex min-h-target items-center gap-2 rounded-md border-2 border-border-control px-3 type-label hover:bg-surface-hover active:bg-primary-tint"
                    >
                      {u}
                      <X size={16} aria-hidden />
                      <span className="sr-only">Quitar</span>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        )}
        <Select label="Quiénes" value={rol} onChange={(e) => setRol(e.target.value as Rol)} className="tablet:max-w-reading">
          <option value="todos">Propietarios y arrendatarios</option>
          <option value="propietario">Solo propietarios</option>
          <option value="arrendatario">Solo arrendatarios</option>
        </Select>
        <FieldNote id="audiencia-error" error={err.audiencia} />
        {eligio && (
          <p role="status" className="type-body text-text-secondary">
            {alcanzados.length === 0 ? (
              `Nadie lo va a recibir. No hay residentes con cuenta activa en esa audiencia.${noAlcanzados.length ? ` ${noAlcanzados.length === 1 ? "1 residente no tiene" : `${noAlcanzados.length} residentes no tienen`} cuenta activa.` : ""}`
            ) : (
              <>
                Lo reciben <strong className="text-text">{alcanzados.length === 1 ? "1 residente" : `${alcanzados.length} residentes`}</strong>.
                {noAlcanzados.length > 0 && ` ${noAlcanzados.length === 1 ? "1 no tiene" : `${noAlcanzados.length} no tienen`} cuenta activa. Avísales por otro medio.`}
              </>
            )}
          </p>
        )}
      </Panel>

      {!(editando && base?.estado === "publicado") && (
        <Panel title="Cuándo">
          <fieldset className="flex flex-col">
            <legend className="sr-only">Cuándo publicar</legend>
            <Radio name="cuando" value="ahora" label="Publicar ahora" checked={cuando === "ahora"} onChange={() => setCuando("ahora")} />
            <Radio name="cuando" value="programar" label="Programar" help="Se puede editar o cancelar hasta esa hora." checked={cuando === "programar"} onChange={() => setCuando("programar")} />
          </fieldset>
          {cuando === "programar" && (
            <div className="flex flex-col gap-6 tablet:flex-row tablet:items-start">
              <Field label="Día" name="dia" type="date" min={HOY} defaultValue={base?.fecha.slice(0, 10)} error={err.dia} required className="tablet:w-filter" />
              <Select label="Hora" name="hora" defaultValue={base ? Number(base.fecha.slice(11, 13)) : 8} className="tablet:w-filter">
                {horas.map((h) => (
                  <option key={h} value={h}>
                    {textoHora(h)}
                  </option>
                ))}
              </Select>
            </div>
          )}
        </Panel>
      )}

      {!incierto && (
      <ActionBar>
        <Button type="submit" loading={enviando}>
          {fallo ? "Reintentar" : editando ? "Guardar cambios" : cuando === "ahora" ? "Publicar" : "Programar"}
        </Button>
        <ButtonLink href={base ? `/administradora/comunicados/detalle?id=${base.id}` : "/administradora/comunicados"} variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
      )}
    </form>
  );
}
