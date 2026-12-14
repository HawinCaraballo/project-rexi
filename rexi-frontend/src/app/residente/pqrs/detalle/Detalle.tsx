"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { AHORA } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { TextArea } from "@/components/ui/Field";
import { Skeleton } from "@/components/ui/DataTable";
import { UndoToast } from "@/components/ui/UndoToast";
import { ErrorAccion } from "@/components/ui/Estados";
import { fechaCorta } from "@/lib/fechas";
import { Datum, PageTitle, Panel } from "../../../_wireframes/Shell";
import { cierreAutomatico, plazo, textoCategoria, textoEstado, textoTipo, type Pqrs } from "../datos";
import { Historial } from "../Historial";
import { ButtonGroup } from "@/components/ui/ButtonGroup";

export function Detalle({ pqrs, estado }: { pqrs: Pqrs; estado: string }) {
  const [p, setP] = useState(pqrs);
  const [cerrando, setCerrando] = useState(false);
  const [deshacer, setDeshacer] = useState<Pqrs | null>(null);
  const [reabriendo, setReabriendo] = useState(false);
  const [err, setErr] = useState<string>();
  const [trabajando, setTrabajando] = useState(false);
  const [aviso, setAviso] = useState<string>();
  const cierre = cierreAutomatico(p);
  // E1: con «error-accion», confirmar o reabrir falla la primera vez; lo escrito se conserva.
  const [fallo, setFallo] = useState<"cerrar" | "reabrir" | null>(null);
  const [yaFallo, setYaFallo] = useState(false);
  const falla = (que: "cerrar" | "reabrir") => {
    if (estado !== "error-accion" || yaFallo) return false;
    setYaFallo(true);
    setFallo(que);
    return true;
  };

  function cerrar() {
    if (falla("cerrar")) return;
    setFallo(null);
    setCerrando(true);
    setTimeout(() => {
      setDeshacer(p);
      setP((x) => ({ ...x, estado: "cerrada", historial: [...x.historial, { fecha: AHORA, tipo: "cerrada", por: x.autor, texto: "Quedó resuelta." }] }));
      setCerrando(false);
    }, 600);
  }

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href={`/residente/pqrs/detalle?id=${p.id}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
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

  function reabrir() {
    const el = document.querySelector<HTMLTextAreaElement>("#comentario");
    const texto = el?.value.trim();
    if (!texto) {
      setErr("Cuenta qué quedó pendiente");
      el?.focus();
      return;
    }
    if (falla("reabrir")) return;
    setFallo(null);
    setTrabajando(true);
    setTimeout(() => {
      setP((x) => ({ ...x, estado: "recibida", reabierta: true, historial: [...x.historial, { fecha: AHORA, tipo: "reabierta", por: x.autor, texto }] }));
      setAviso("PQRS reabierta. Vuelve a la bandeja de la administración.");
      setReabriendo(false);
      setTrabajando(false);
    }, 800);
  }

  return (
    <>
      <PageTitle title={`${textoTipo[p.tipo]} de ${textoCategoria[p.categoria].toLowerCase()}`} description={p.numero} />
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}
      <Panel>
        <dl className="grid grid-cols-2 gap-4 tablet:grid-cols-4">
          <Datum label="Estado">{textoEstado[p.estado]}</Datum>
          <Datum label="Radicada">{fechaCorta(p.creada)}</Datum>
          {(p.estado === "recibida" || p.estado === "en_tramite") &&
            (plazo(p).estado === "vencida" ? <Datum label="Plazo de respuesta">{`Venció el ${fechaCorta(plazo(p).vence)}`}</Datum> : <Datum label="Respuesta a más tardar">{fechaCorta(plazo(p).vence)}</Datum>)}
          <Datum label="Unidad">{p.unidadId}</Datum>
        </dl>
      </Panel>

      {p.estado === "respondida" && !p.reabierta && (
        <Panel title="¿Quedó resuelta?">
          <p className="type-body-sm text-text-secondary">Si no respondes, se cierra sola el {fechaCorta(cierre!)}. Solo se puede reabrir una vez.</p>
          {fallo && <ErrorAccion que={fallo === "cerrar" ? "confirmar que quedó resuelta" : "reabrir la PQRS"} />}
          {reabriendo ? (
            <>
              <TextArea id="comentario" label="Qué quedó pendiente" rows={3} maxLength={600} error={err} required onChange={() => setErr(undefined)} />
              <ButtonGroup>
                <Button loading={trabajando} onClick={reabrir}>
                  Reabrir
                </Button>
                <Button variant="ghost" onClick={() => setReabriendo(false)}>
                  Cancelar
                </Button>
              </ButtonGroup>
            </>
          ) : (
            <ButtonGroup>
              <Button loading={cerrando} onClick={cerrar}>
                Sí, quedó resuelta
              </Button>
              <Button variant="secondary" onClick={() => setReabriendo(true)}>
                No, reabrir
              </Button>
            </ButtonGroup>
          )}
        </Panel>
      )}

      {p.estado === "respondida" && p.reabierta && (
        <Panel title="¿Quedó resuelta?">
          <p className="type-body-sm text-text-secondary">Ya se reabrió una vez. Si sigue sin resolverse, crea una nueva PQRS y queda enlazada a esta. Se cierra sola el {fechaCorta(cierre!)}.</p>
          {fallo && <ErrorAccion que="confirmar que quedó resuelta" />}
          <ButtonGroup>
            <Button loading={cerrando} onClick={cerrar}>
              Sí, quedó resuelta
            </Button>
            <ButtonLink href={`/residente/pqrs/nueva?enlazada=${p.id}`} variant="secondary">
              Crear una nueva
            </ButtonLink>
          </ButtonGroup>
        </Panel>
      )}

      {/* El texto original va en su propia sección, antes del historial. */}
      <section aria-labelledby="solicitud" className="flex flex-col gap-2">
        <h2 id="solicitud" className="type-title-3">
          Tu solicitud
        </h2>
        <p className="max-w-reading whitespace-pre-line type-body">{p.texto}</p>
      </section>

      <section aria-labelledby="historial" className="flex flex-col gap-2">
        <h2 id="historial" className="type-title-3">
          Historial
        </h2>
        <Historial eventos={p.historial} />
      </section>

      <UndoToast
        open={deshacer !== null}
        message="PQRS cerrada. Gracias por confirmar."
        onClose={() => setDeshacer(null)}
        onUndo={() => {
          setP(deshacer!);
          setDeshacer(null);
        }}
      />
    </>
  );
}
