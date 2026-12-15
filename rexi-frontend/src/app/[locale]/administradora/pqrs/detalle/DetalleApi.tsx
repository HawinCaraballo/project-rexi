"use client";

import { useState, type FormEvent } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Radio } from "@/components/ui/Choice";
import { Skeleton } from "@/components/ui/DataTable";
import { NoExiste, ResultadoIncierto } from "@/components/ui/Estados";
import { TextArea } from "@/components/ui/Field";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaCorta } from "@/lib/fechas";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useAnswerPqrs, usePqrs } from "@/modules/pqrs/hooks/usePqrs";
import {
  estadoDe,
  eventos,
  pendienteApi,
  textoPlazoApi,
  type PqrsDetail,
} from "@/modules/pqrs/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { textoEstado } from "../../../residente/pqrs/datos";
import { Historial } from "../../../residente/pqrs/Historial";
import { quePqrsApi } from "../BandejaApi";

/** Cómo se cerró (F8b). */
function textoCierre(p: PqrsDetail): string | undefined {
  if (p.status !== "closed" || !p.closedAt) return undefined;
  const dia = fechaCorta(p.closedAt);
  if (p.closure === "automatic")
    return `Se cerró sola el ${dia}, 5 días después de la respuesta, sin que el residente la confirmara.`;
  if (p.closure === "contractEnded")
    return `Se cerró el ${dia} al terminar el contrato del arrendatario. Ya no tiene acceso.`;
  const quien = p.events.findLast((e) => e.kind === "closed")?.by ?? p.author;
  return `${quien} confirmó la respuesta y la cerró el ${dia}.`;
}

/** A6 Detalle de la PQRS con la API (CU-1.08.07): responder o dejar en trámite. */
export function DetalleApi({ id }: { id: string }) {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const q = usePqrs(listo ? complexId : null, id);
  const enviar = useAnswerPqrs(complexId);
  const [accion, setAccion] = useState<"responder" | "tramite">("responder");
  const [err, setErr] = useState<string>();
  const [fallo, setFallo] = useState(false);
  const [aviso, setAviso] = useState<string>();
  // Responder no se repite a ciegas: si no hubo respuesta del servidor, se revisa el historial.
  const [incierto, setIncierto] = useState(false);

  if (q.isError && !q.data) {
    if (isApiError(q.error) && q.error.status === 404)
      return (
        <NoExiste
          titulo="Esta PQRS no existe"
          descripcion="El enlace es viejo o está incompleto."
          volver="/administradora/pqrs"
          etiqueta="Ver la bandeja"
        />
      );
    return (
      <Banner
        tone="error"
        action={
          <Button
            size="sm"
            variant="secondary"
            onClick={() => void q.refetch()}
          >
            Reintentar
          </Button>
        }
      >
        No se pudo cargar la PQRS. Revisa la conexión e intenta de nuevo.
      </Banner>
    );
  }
  const p = q.data;
  if (!p)
    return (
      <div aria-busy="true" className="flex flex-col gap-4">
        <span className="sr-only">Cargando PQRS</span>
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="h-32 w-full" />
      </div>
    );

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const el = e.currentTarget.elements.namedItem(
      "texto",
    ) as HTMLTextAreaElement;
    const texto = el.value.trim();
    const responder = accion === "responder";
    if (responder && !texto) {
      setErr("Escribe la respuesta");
      el.focus();
      return;
    }
    enviar.mutate(
      { id: p!.id, answer: responder, text: texto },
      {
        onSuccess: () => {
          setFallo(false);
          setAviso(
            responder
              ? "Respuesta enviada. Le avisaremos al residente."
              : texto
                ? "Queda en trámite. Le avisaremos al residente con tu nota."
                : "Queda en trámite.",
          );
          el.value = "";
        },
        onError: (error) => {
          const campo = fieldErrors(error, { text: "texto" as const }).texto;
          if (campo) {
            setErr(campo);
            el.focus();
            return;
          }
          if (!isApiError(error) && responder) return setIncierto(true);
          setFallo(true);
        },
      },
    );
  }

  const cierre = textoCierre(p);
  const pl = p.deadline;

  return (
    <>
      <PageTitle
        title={quePqrsApi(p)}
        description={`${p.number}${p.linkedTo ? `, enlazada a ${p.linkedTo}` : ""}`}
      />
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle
            size={24}
            aria-hidden
            className="shrink-0 text-secondary"
          />
          {aviso}
        </p>
      )}
      {pendienteApi(p) && pl && pl.state !== "onTime" && (
        <Banner tone={pl.state === "overdue" ? "error" : "warning"}>
          {pl.state === "overdue"
            ? `Venció el ${fechaCorta(pl.due)}${p.reopened ? ", después de reabierta" : ""}.`
            : `${textoPlazoApi(pl, fechaCorta)}. Vence el ${fechaCorta(pl.due)}.`}
        </Banner>
      )}
      <Panel>
        <dl className="grid grid-cols-2 gap-4 tablet:grid-cols-3">
          <Datum label="Estado">
            {p.reopened
              ? `${textoEstado[estadoDe[p.status]]}, reabierta`
              : textoEstado[estadoDe[p.status]]}
          </Datum>
          <Datum label="Unidad">{p.unit}</Datum>
          <Datum label="Quién">{p.author}</Datum>
        </dl>
      </Panel>

      <Panel title="Historial">
        <p className="max-w-reading whitespace-pre-line type-body">{p.text}</p>
        <Historial eventos={eventos(p)} />
      </Panel>

      {incierto ? (
        <ResultadoIncierto
          revisar="el historial de la PQRS"
          href={`/administradora/pqrs/detalle?id=${p.id}`}
          etiqueta="Recargar la PQRS"
        />
      ) : pendienteApi(p) ? (
        <form noValidate onSubmit={onSubmit} className="flex flex-col gap-4">
          {fallo && (
            <Banner tone="error">
              No se pudo enviar. Revisa la conexión y vuelve a intentarlo; tu
              texto sigue aquí.
            </Banner>
          )}
          <Panel title="Tu respuesta">
            <fieldset className="flex flex-col">
              <legend className="sr-only">Qué haces</legend>
              <Radio
                name="accion"
                value="responder"
                label="Responder"
                help="Queda respondida. El residente confirma o reabre."
                checked={accion === "responder"}
                onChange={() => {
                  setAccion("responder");
                  setErr(undefined);
                }}
              />
              <Radio
                name="accion"
                value="tramite"
                label="Dejar en trámite"
                help="Sigue abierta. La nota es opcional."
                checked={accion === "tramite"}
                onChange={() => {
                  setAccion("tramite");
                  setErr(undefined);
                }}
              />
            </fieldset>
            <TextArea
              label={
                accion === "responder" ? "Respuesta" : "Nota para el residente"
              }
              name="texto"
              rows={4}
              maxLength={1200}
              // F8: una queja sobre otro residente se responde sin revelar sus datos.
              help={
                p.category === "noise"
                  ? "No incluyas nombres ni datos de otros residentes."
                  : accion === "tramite"
                    ? "Opcional"
                    : undefined
              }
              error={err}
              required={accion === "responder"}
              onChange={() => setErr(undefined)}
            />
          </Panel>
          <ActionBar>
            <Button type="submit" loading={enviar.isPending}>
              {fallo
                ? "Reintentar"
                : accion === "responder"
                  ? "Enviar respuesta"
                  : "Dejar en trámite"}
            </Button>
          </ActionBar>
        </form>
      ) : p.status === "answered" && p.autoCloseOn ? (
        <Banner tone="info">
          Esperando que el residente confirme. Si no responde, se cierra sola el{" "}
          {fechaCorta(p.autoCloseOn)}.
        </Banner>
      ) : cierre ? (
        <p className="type-body text-text-secondary">{cierre}</p>
      ) : null}
    </>
  );
}
