"use client";

import { useState, type FormEvent } from "react";
import { CheckCircle, Image as Foto } from "@phosphor-icons/react";
import { AHORA } from "@/data";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Radio } from "@/components/ui/Choice";
import { TextArea } from "@/components/ui/Field";
import { Skeleton } from "@/components/ui/DataTable";
import { ResultadoIncierto } from "@/components/ui/Estados";
import { fechaCorta } from "@/lib/fechas";
import { Datum, PageTitle, Panel } from "../../../_wireframes/Shell";
import { cierreAutomatico, pendiente, plazo, textoEstado, textoPlazo, type Pqrs } from "../../../residente/pqrs/datos";
import { Historial } from "../../../residente/pqrs/Historial";
import { quePqrs } from "../Bandeja";

/** Quien responde en el prototipo. */
const YO = "Carolina Ruiz";

/** Cómo se cerró, según el último evento «cerrada» del historial (F8b). */
function textoCierre(p: Pqrs): string | undefined {
  const e = p.historial.findLast((x) => x.tipo === "cerrada");
  if (p.estado !== "cerrada" || !e) return undefined;
  const dia = fechaCorta(e.fecha);
  if (e.por === "Cierre automático") return `Se cerró sola el ${dia}, 5 días después de la respuesta, sin que el residente la confirmara.`;
  if (e.por === "Cierre por fin de contrato") return `Se cerró el ${dia} al terminar el contrato del arrendatario. Ya no tiene acceso.`;
  return `${e.por} confirmó la respuesta y la cerró el ${dia}.`;
}

export function Detalle({ pqrs, estado }: { pqrs: Pqrs; estado: string }) {
  const [p, setP] = useState(pqrs);
  const [accion, setAccion] = useState<"responder" | "tramite">("responder");
  const [err, setErr] = useState<string>();
  const [enviando, setEnviando] = useState(false);
  const [fallo, setFallo] = useState(false);
  const [aviso, setAviso] = useState<string>();
  // E2: responder no se repite a ciegas (el residente la recibiría dos veces).
  const [incierto, setIncierto] = useState(false);

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href={`/administradora/pqrs/detalle?id=${p.id}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar la PQRS.
      </Banner>
    );
  if (estado === "cargando")
    return (
      <div aria-busy="true" className="flex flex-col gap-4">
        <span className="sr-only">Cargando PQRS</span>
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="h-32 w-full" />
      </div>
    );

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const el = e.currentTarget.elements.namedItem("texto") as HTMLTextAreaElement;
    const texto = el.value.trim();
    if (accion === "responder" && !texto) {
      setErr("Escribe la respuesta");
      el.focus();
      return;
    }
    setEnviando(true);
    setTimeout(() => {
      setEnviando(false);
      if (estado === "tiempo-agotado") return setIncierto(true);
      // Escenario de error: la primera vez falla y el texto se conserva.
      if (estado === "error-envio" && !fallo) {
        setFallo(true);
        return;
      }
      setFallo(false);
      setP((x) =>
        accion === "responder"
          ? { ...x, estado: "respondida", historial: [...x.historial, { fecha: AHORA, tipo: "respuesta", por: YO, texto }] }
          : { ...x, estado: "en_tramite", historial: [...x.historial, { fecha: AHORA, tipo: "nota", por: YO, texto: texto || undefined }] },
      );
      setAviso(accion === "responder" ? "Respuesta enviada. Le avisaremos al residente." : texto ? "Queda en trámite. Le avisaremos al residente con tu nota." : "Queda en trámite.");
      el.value = "";
    }, 800);
  }

  const pl = plazo(p);
  const cierre = textoCierre(p);

  return (
    <>
      <PageTitle title={quePqrs(p)} description={`${p.numero}${p.enlazadaA ? `, enlazada a ${p.enlazadaA}` : ""}`} />
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}
      {pendiente(p) && pl.estado !== "a_tiempo" && (
        <Banner tone={pl.estado === "vencida" ? "error" : "warning"}>
          {pl.estado === "vencida" ? `Venció el ${fechaCorta(pl.vence)}${p.reabierta ? ", después de reabierta" : ""}.` : `${textoPlazo(p)}. Vence el ${fechaCorta(pl.vence)}.`}
        </Banner>
      )}
      {/* C19: el resumen y el historial van en Panel. «Radicada» ya está en el historial. */}
      <Panel>
        <dl className="grid grid-cols-2 gap-4 tablet:grid-cols-3">
          <Datum label="Estado">{p.reabierta ? `${textoEstado[p.estado]}, reabierta` : textoEstado[p.estado]}</Datum>
          <Datum label="Unidad">{p.unidadId}</Datum>
          <Datum label="Quién">{p.autor}</Datum>
        </dl>
      </Panel>

      <Panel title="Historial">
        <p className="max-w-reading type-body">{p.texto}</p>
        {p.foto && (
          <p className="flex items-center gap-2 type-body-sm text-text-secondary">
            <Foto size={20} aria-hidden />
            {p.foto}
          </p>
        )}
        <Historial eventos={p.historial} />
      </Panel>

      {incierto ? (
        <ResultadoIncierto revisar="el historial de la PQRS" href={`/administradora/pqrs/detalle?id=${p.id}`} etiqueta="Recargar la PQRS" />
      ) : pendiente(p) ? (
        <form noValidate onSubmit={onSubmit} className="flex flex-col gap-4">
          {fallo && <Banner tone="error">No se pudo enviar. Revisa la conexión y vuelve a intentarlo; tu texto sigue aquí.</Banner>}
          <Panel title="Tu respuesta">
            <fieldset className="flex flex-col">
              <legend className="sr-only">Qué haces</legend>
              <Radio name="accion" value="responder" label="Responder" help="Queda respondida. El residente confirma o reabre." checked={accion === "responder"} onChange={() => {
                setAccion("responder");
                setErr(undefined);
              }} />
              <Radio name="accion" value="tramite" label="Dejar en trámite" help="Sigue abierta. La nota es opcional." checked={accion === "tramite"} onChange={() => {
                setAccion("tramite");
                setErr(undefined);
              }} />
            </fieldset>
            <TextArea
              label={accion === "responder" ? "Respuesta" : "Nota para el residente"}
              name="texto"
              rows={4}
              maxLength={1200}
              // F8: una queja sobre otro residente se responde sin revelar sus datos.
              help={p.categoria === "ruido" ? "No incluyas nombres ni datos de otros residentes." : accion === "tramite" ? "Opcional" : undefined}
              error={err}
              required={accion === "responder"}
              onChange={() => setErr(undefined)}
            />
          </Panel>
          <ActionBar>
            <Button type="submit" loading={enviando}>
              {fallo ? "Reintentar" : accion === "responder" ? "Enviar respuesta" : "Dejar en trámite"}
            </Button>
          </ActionBar>
        </form>
      ) : p.estado === "respondida" ? (
        <Banner tone="info">Esperando que el residente confirme. Si no responde, se cierra sola el {fechaCorta(cierreAutomatico(p)!)}.</Banner>
      ) : cierre ? (
        <p className="type-body text-text-secondary">{cierre}</p>
      ) : null}
    </>
  );
}
