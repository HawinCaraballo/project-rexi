"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Skeleton } from "@/components/ui/DataTable";
import { ErrorAccion, NoExiste } from "@/components/ui/Estados";
import { TextArea } from "@/components/ui/Field";
import { UndoToast } from "@/components/ui/UndoToast";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaCorta } from "@/lib/fechas";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyPqrs, useMyPqrsAction } from "@/modules/pqrs/hooks/usePqrs";
import {
  categoriaDe,
  estadoDe,
  eventos,
  pendienteApi,
  tipoDe,
} from "@/modules/pqrs/types";
import { textoCategoria, textoEstado, textoTipo } from "../datos";
import { Historial } from "../Historial";

/** C5 Detalle de la PQRS con la API (CU-1.08.08): confirmar con deshacer, o reabrir una sola vez. */
export function DetalleApi({ id }: { id: string }) {
  const listo = useRequireSession();
  const q = useMyPqrs(listo ? id : null);
  const accion = useMyPqrsAction();
  const [reabriendo, setReabriendo] = useState(false);
  const [err, setErr] = useState<string>();
  const [fallo, setFallo] = useState<"cerrar" | "reabrir" | null>(null);
  const [deshacer, setDeshacer] = useState(false);
  const [aviso, setAviso] = useState<string>();

  if (q.isError && !q.data) {
    if (
      isApiError(q.error) &&
      (q.error.status === 404 || q.error.status === 403)
    )
      return (
        <NoExiste
          titulo="Esta PQRS no existe"
          descripcion="El enlace es viejo o está incompleto."
          volver="/residente/pqrs"
          etiqueta="Ver mis PQRS"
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
        No pudimos cargar la PQRS. Revisa tu conexión e intenta de nuevo.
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

  const cerrar = () => {
    setFallo(null);
    setAviso(undefined);
    accion.mutate(
      { id: p.id, action: "confirm" },
      { onSuccess: () => setDeshacer(true), onError: () => setFallo("cerrar") },
    );
  };

  const reabrir = () => {
    const el = document.querySelector<HTMLTextAreaElement>("#comentario");
    const texto = el?.value.trim() ?? "";
    if (!texto) {
      setErr("Cuenta qué quedó pendiente");
      el?.focus();
      return;
    }
    setFallo(null);
    accion.mutate(
      { id: p.id, action: "reopen", text: texto },
      {
        onSuccess: () => {
          setAviso("PQRS reabierta. Vuelve a la bandeja de la administración.");
          setReabriendo(false);
        },
        onError: (e) => {
          const campo = fieldErrors(e, { text: "texto" as const }).texto;
          if (campo) return setErr(campo);
          setFallo("reabrir");
        },
      },
    );
  };

  return (
    <>
      <PageTitle
        title={`${textoTipo[tipoDe[p.type]]} de ${textoCategoria[categoriaDe[p.category]].toLowerCase()}`}
        description={p.number}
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
      <Panel>
        <dl className="grid grid-cols-2 gap-4 tablet:grid-cols-4">
          <Datum label="Estado">{textoEstado[estadoDe[p.status]]}</Datum>
          <Datum label="Radicada">{fechaCorta(p.createdAt)}</Datum>
          {pendienteApi(p) &&
            p.deadline &&
            (p.deadline.state === "overdue" ? (
              <Datum label="Plazo de respuesta">{`Venció el ${fechaCorta(p.deadline.due)}`}</Datum>
            ) : (
              <Datum label="Respuesta a más tardar">
                {fechaCorta(p.deadline.due)}
              </Datum>
            ))}
          <Datum label="Unidad">{p.unit}</Datum>
        </dl>
      </Panel>

      {p.status === "answered" && !p.reopened && (
        <Panel title="¿Quedó resuelta?">
          <p className="type-body-sm text-text-secondary">
            Si no respondes, se cierra sola el {fechaCorta(p.autoCloseOn!)}.
            Solo se puede reabrir una vez.
          </p>
          {fallo && (
            <ErrorAccion
              que={
                fallo === "cerrar"
                  ? "confirmar que quedó resuelta"
                  : "reabrir la PQRS"
              }
            />
          )}
          {reabriendo ? (
            <>
              <TextArea
                id="comentario"
                label="Qué quedó pendiente"
                rows={3}
                maxLength={600}
                error={err}
                required
                onChange={() => setErr(undefined)}
              />
              <ButtonGroup>
                <Button loading={accion.isPending} onClick={reabrir}>
                  Reabrir
                </Button>
                <Button variant="ghost" onClick={() => setReabriendo(false)}>
                  Cancelar
                </Button>
              </ButtonGroup>
            </>
          ) : (
            <ButtonGroup>
              <Button loading={accion.isPending} onClick={cerrar}>
                Sí, quedó resuelta
              </Button>
              <Button variant="secondary" onClick={() => setReabriendo(true)}>
                No, reabrir
              </Button>
            </ButtonGroup>
          )}
        </Panel>
      )}

      {p.status === "answered" && p.reopened && (
        <Panel title="¿Quedó resuelta?">
          <p className="type-body-sm text-text-secondary">
            Ya se reabrió una vez. Si sigue sin resolverse, crea una nueva PQRS
            y queda enlazada a esta. Se cierra sola el{" "}
            {fechaCorta(p.autoCloseOn!)}.
          </p>
          {fallo && <ErrorAccion que="confirmar que quedó resuelta" />}
          <ButtonGroup>
            <Button loading={accion.isPending} onClick={cerrar}>
              Sí, quedó resuelta
            </Button>
            <ButtonLink
              href={`/residente/pqrs/nueva?enlazada=${p.id}`}
              variant="secondary"
            >
              Crear una nueva
            </ButtonLink>
          </ButtonGroup>
        </Panel>
      )}

      <section aria-labelledby="solicitud" className="flex flex-col gap-2">
        <h2 id="solicitud" className="type-title-3">
          Tu solicitud
        </h2>
        <p className="max-w-reading whitespace-pre-line type-body">{p.text}</p>
      </section>

      <section aria-labelledby="historial" className="flex flex-col gap-2">
        <h2 id="historial" className="type-title-3">
          Historial
        </h2>
        <Historial eventos={eventos(p)} />
      </section>

      <UndoToast
        open={deshacer}
        message="PQRS cerrada. Gracias por confirmar."
        onClose={() => setDeshacer(false)}
        onUndo={() => {
          setDeshacer(false);
          accion.mutate({ id: p.id, action: "undo" });
        }}
      />
    </>
  );
}
