"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { iconoDeZona } from "@/components/ui/iconos";
import { Field, FieldNote, TextArea } from "@/components/ui/Field";
import { ChoiceTile } from "@/components/ui/ChoiceTile";
import { Skeleton } from "@/components/ui/DataTable";
import { ErrorAccion } from "@/components/ui/Estados";
import { Datum, Panel } from "../../../_wireframes/Shell";
import { CLAVE_RESERVA } from "../MisReservas";
import {
  HOY,
  bloqueadaPorMora,
  bloquesDe,
  estadoBloque,
  fechaDia,
  nombreDia,
  reglaIncumplida,
  reservasIniciales,
  sumarDiasISO,
  textoBloque,
  zonaPorId,
  zonas,
  type Reserva,
  type Zona,
} from "../datos";

const DIAS = 14;
const proximos = Array.from({ length: DIAS }, (_, i) => sumarDiasISO(HOY, i));

/** Siguiente bloque libre que cumple las reglas, para sugerirlo. */
function sugerencia(z: Zona, desde: string, unidad: string, lista: Reserva[]): { dia: string; hora: number } | undefined {
  for (const dia of proximos.filter((d) => d >= desde)) {
    if (reglaIncumplida(z, dia, unidad, lista)) continue;
    const hora = bloquesDe(z).find((h) => estadoBloque(z, dia, h, lista) === "libre");
    if (hora !== undefined) return { dia, hora };
  }
  return undefined;
}

export function NuevaReserva({ unidad, escenario }: { unidad: string; escenario: string }) {
  const router = useRouter();
  const [lista, setLista] = useState<Reserva[]>(reservasIniciales);
  // «Cargando el calendario»: la zona ya está elegida y los días aún no llegan.
  const [zonaId, setZonaId] = useState<string | null>(escenario === "cargando" ? zonas[0].id : null);
  const [fallo, setFallo] = useState(false);
  const [dia, setDia] = useState<string | null>(null);
  const [hora, setHora] = useState<number | null>(null);
  const [err, setErr] = useState<{ zona?: string; bloque?: string; personas?: string }>({});
  const [regla, setRegla] = useState<string>();
  const [conflicto, setConflicto] = useState(false);
  const [huboConflicto, setHuboConflicto] = useState(false);
  const [enviando, setEnviando] = useState(false);
  const z = zonaId ? zonaPorId(zonaId) : undefined;

  if (bloqueadaPorMora(unidad))
    return (
      <Banner tone="warning" action={<ButtonLink href={`/residente/mi-cuenta?unidad=${unidad}`} size="sm" variant="secondary">Ver mi cuenta</ButtonLink>}>
        Tu unidad tiene cuotas vencidas y el conjunto bloquea las reservas nuevas por mora. Al ponerte al día puedes reservar otra vez. Tus reservas ya confirmadas se mantienen.
      </Banner>
    );

  const sug = z && dia ? sugerencia(z, dia, unidad, lista) : undefined;

  function elegirZona(id: string) {
    setZonaId(id);
    setDia(null);
    setHora(null);
    setRegla(undefined);
    setConflicto(false);
    setErr({});
  }

  function elegirDia(d: string) {
    setDia(d);
    setHora(null);
    setConflicto(false);
    setRegla(z ? reglaIncumplida(z, d, unidad, lista) : undefined);
    setErr((e) => ({ ...e, bloque: undefined }));
  }

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const personas = Number(d.get("personas"));
    const next = {
      zona: z ? undefined : "Elige la zona",
      bloque: !z ? undefined : !dia || hora === null ? "Elige el día y la hora" : regla ? "Elige otro día" : undefined,
      personas: !z ? undefined : !personas || personas < 1 ? "Escribe cuántas personas van" : personas > z.capacidad ? `Caben hasta ${z.capacidad} personas` : undefined,
    };
    setErr(next);
    const primero = (["zona", "bloque", "personas"] as const).find((k) => next[k]);
    if (primero) {
      const el = primero === "personas" ? (e.currentTarget.elements.namedItem("personas") as HTMLElement) : document.getElementById(`${primero}-grupo`)?.querySelector<HTMLElement>("input:not([disabled])");
      el?.focus();
      return;
    }
    // Escenario: otro residente confirmó el mismo bloque segundos antes. Gana el primero.
    if (escenario === "conflicto" && !huboConflicto) {
      setHuboConflicto(true);
      setLista((l) => [...l, { id: "otro", zonaId: z!.id, unidadId: "B-201", quien: "Otro residente", dia: dia!, hora: hora!, personas: 4, estado: "confirmada", creada: HOY }]);
      setConflicto(true);
      setHora(null);
      return;
    }
    // E1: guardar falla la primera vez. Lo elegido se conserva y el botón dice «Reintentar».
    if (escenario === "error-accion" && !fallo) {
      setFallo(true);
      return;
    }
    const nueva: Reserva = {
      id: "res-nueva",
      zonaId: z!.id,
      unidadId: unidad,
      quien: "Tú",
      dia: dia!,
      hora: hora!,
      personas,
      nota: String(d.get("nota") ?? "").trim() || undefined,
      estado: z!.requiereAprobacion ? "pendiente" : "confirmada",
      creada: HOY,
    };
    setEnviando(true);
    sessionStorage.setItem(CLAVE_RESERVA, JSON.stringify(nueva));
    setTimeout(() => router.push("/residente/reservas?hecha=1"), 800);
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {/* E9 (H04): con mora y el comprobante en validación, los bloqueos se suspenden. Informa, no bloquea. */}
      {escenario === "validacion" && <Banner tone="info">Tu comprobante está en validación. Mientras tanto puedes reservar.</Banner>}
      <Panel title="Zona">
        <fieldset id="zona-grupo" className="grid grid-cols-1 gap-2 tablet:grid-cols-3" aria-describedby={err.zona ? "zona-error" : undefined}>
          <legend className="sr-only">Zona</legend>
          {zonas.map((x) => (
            <ChoiceTile
              icon={iconoDeZona(x.id)}
              key={x.id}
              name="zona"
              value={x.id}
              checked={zonaId === x.id}
              onChange={() => elegirZona(x.id)}
              label={x.nombre}
              help={`Hasta ${x.capacidad} personas, ${x.requiereAprobacion ? "la aprueba la administración" : "se confirma al instante"}`}
            />
          ))}
        </fieldset>
        <FieldNote id="zona-error" error={err.zona} />
        {z && (
          <dl className="grid grid-cols-2 gap-4 border-t-2 border-divider pt-4 tablet:grid-cols-4">
            <Datum label="Antelación" numeric>{z.antelacion === 0 ? "El mismo día" : z.antelacion === 1 ? "1 día" : `${z.antelacion} días`}</Datum>
            <Datum label="Cancelar hasta" numeric>{z.cancelarHasta} horas antes</Datum>
            <Datum label="Máximo al mes" numeric>{z.maximoMes === 1 ? "1 reserva" : `${z.maximoMes} reservas`}</Datum>
            <Datum label="Bloques de" numeric>{z.bloque === 1 ? "1 hora" : `${z.bloque} horas`}</Datum>
          </dl>
        )}
      </Panel>

      {z && (
        <Panel title="Día y hora">
          {escenario === "cargando" ? (
            <div aria-busy="true" className="grid grid-cols-4 gap-2 tablet:grid-cols-7">
              <span className="sr-only">Cargando el calendario</span>
              {Array.from({ length: DIAS }, (_, i) => (
                <Skeleton key={i} className="h-16 rounded-md" />
              ))}
            </div>
          ) : (
          <div id="bloque-grupo" className="flex flex-col gap-4" aria-describedby={err.bloque ? "bloque-error" : undefined}>
            <fieldset className="flex flex-col gap-2">
              <legend className="mb-2 type-label">Día</legend>
              <div className="grid grid-cols-4 gap-2 tablet:grid-cols-7">
                {proximos.map((d) => {
                  const cerrado = bloquesDe(z).every((h) => estadoBloque(z, d, h, lista) === "cerrado");
                  return (
                    <ChoiceTile key={d} name="dia" value={d} checked={dia === d} disabled={cerrado} onChange={() => elegirDia(d)} label={`${fechaDia(d)}${cerrado ? ", cerrado" : ""}`}>
                      <span className="type-caption">{nombreDia(d)}</span>
                      <span className="tabular-nums">{Number(d.slice(8))}</span>
                    </ChoiceTile>
                  );
                })}
              </div>
            </fieldset>

            {dia && regla && (
              <Banner
                tone="warning"
                action={
                  sug ? (
                    <Button size="sm" variant="secondary" onClick={() => {
                      setDia(sug.dia);
                      setHora(sug.hora);
                      setRegla(undefined);
                    }}>
                      Usar {nombreDia(sug.dia)} {Number(sug.dia.slice(8))}
                    </Button>
                  ) : undefined
                }
              >
                {regla}
              </Banner>
            )}

            {conflicto && (
              <Banner
                tone="warning"
                action={
                  sug ? (
                    <Button size="sm" variant="secondary" onClick={() => {
                      setDia(sug.dia);
                      setHora(sug.hora);
                      setConflicto(false);
                    }}>
                      Usar ese
                    </Button>
                  ) : undefined
                }
              >
                Alguien reservó ese bloque justo antes que tú. Elige otro{sug ? `: el más cercano libre es ${fechaDia(sug.dia)}, ${textoBloque(z, sug.hora)}` : ""}.
              </Banner>
            )}

            {dia && !regla && (
              <fieldset className="flex flex-col gap-2">
                <legend className="mb-2 type-label">Hora, {fechaDia(dia)}</legend>
                <div className="grid grid-cols-2 gap-2 tablet:grid-cols-4">
                  {bloquesDe(z).map((h) => {
                    const e = estadoBloque(z, dia, h, lista);
                    return (
                      <ChoiceTile key={h} name="hora" value={String(h)} checked={hora === h} disabled={e !== "libre"} onChange={() => {
                        setHora(h);
                        setConflicto(false);
                        setErr((x) => ({ ...x, bloque: undefined }));
                      }} label={`${textoBloque(z, h)}${e === "ocupado" ? ", ocupado" : e === "cerrado" ? ", no disponible" : ""}`}>
                        <span className="tabular-nums">{textoBloque(z, h)}</span>
                        {e !== "libre" && <span className="type-caption">{e === "ocupado" ? "Ocupado" : "No disponible"}</span>}
                      </ChoiceTile>
                    );
                  })}
                </div>
              </fieldset>
            )}
          </div>
          )}
          <FieldNote id="bloque-error" error={err.bloque} />
        </Panel>
      )}

      {z && (
        <Panel title="Detalles">
          <Field label="Personas" name="personas" type="number" inputMode="numeric" min={1} max={z.capacidad} help={`Hasta ${z.capacidad}`} error={err.personas} required className="tablet:max-w-filter" />
          <TextArea label="Nota para la administración" name="nota" help="Opcional" rows={2} />
        </Panel>
      )}

      {fallo && <ErrorAccion que="guardar la reserva" />}
      <ActionBar note={!z ? undefined : z.requiereAprobacion ? "El bloque queda apartado mientras la administración la aprueba." : "Sin costo. Se confirma al instante."}>
        <Button type="submit" loading={enviando}>
          {fallo ? "Reintentar" : z?.requiereAprobacion ? "Solicitar reserva" : "Reservar"}
        </Button>
        <ButtonLink href="/residente/reservas" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
