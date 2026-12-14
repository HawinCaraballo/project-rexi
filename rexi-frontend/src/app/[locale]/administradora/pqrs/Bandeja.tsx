"use client";

import { BarraLista } from "@/components/ui/BarraLista";
import { Filtrar } from "@/components/ui/Filtrar";
import { useState } from "react";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { TiempoAgotado } from "@/components/ui/Estados";
import { Tag } from "@/components/ui/Status";
import { fechaCorta } from "@/lib/fechas";
import { pendiente, plazo, pqrsIniciales, quienRespondio, textoEstado, textoPlazo, textoTipo, type Pqrs } from "../../residente/pqrs/datos";

const POR_PAGINA = 20;
type Mostrar = "por-responder" | "respondidas" | "cerradas" | "todas";
type FiltroPlazo = "todos" | "por_vencer" | "vencida";

/** «Qué» dicho como frase: «Reclamo de cobro», «Queja por ruido». */
const sobre: Record<Pqrs["categoria"], string> = { ruido: " por ruido", mantenimiento: " de mantenimiento", seguridad: " de seguridad", cobro: " de cobro", otro: "" };
export const quePqrs = (p: Pqrs) => `${textoTipo[p.tipo]}${sobre[p.categoria]}`;

const columnas: Column<Pqrs>[] = [
  { key: "numero", header: "PQRS", mobile: "title", render: (p) => <span className="font-medium">{p.numero}</span> },
  { key: "plazo", header: "Plazo", mobile: "status", render: (p) =>
      // Un plazo holgado es un dato, no un estado: va en texto. Solo «por vencer» y «vencida» llevan chip.
      !pendiente(p) ? textoEstado[p.estado] : plazo(p).estado === "vencida" ? <Tag tone="error">{textoPlazo(p)}</Tag> : plazo(p).estado === "por_vencer" ? <Tag tone="aviso">{textoPlazo(p)}</Tag> : textoPlazo(p) },
  { key: "unidad", header: "Unidad", render: (p) => p.unidadId },
  { key: "que", header: "Qué", render: quePqrs },
  { key: "fecha", header: "Radicada", render: (p) => fechaCorta(p.creada) },
  { key: "estado", header: "Estado", render: (p) => (p.reabierta ? `${textoEstado[p.estado]}, reabierta` : textoEstado[p.estado]) },
  { key: "responsable", header: "Responsable", render: (p) => quienRespondio(p) ?? "" },
];

const opcionesMostrar: { value: Mostrar; label: string }[] = [
  { value: "por-responder", label: "Por responder" },
  { value: "respondidas", label: "Respondidas" },
  { value: "cerradas", label: "Cerradas" },
  { value: "todas", label: "Todas" },
];

const opcionesPlazo: { value: FiltroPlazo; label: string }[] = [
  { value: "todos", label: "Cualquier plazo" },
  { value: "por_vencer", label: "Por vencer" },
  { value: "vencida", label: "Vencidas" },
];

export function Bandeja({ estado }: { estado: string }) {
  const [mostrar, setMostrar] = useState<Mostrar>("por-responder");
  const [filtro, setFiltro] = useState<FiltroPlazo>("todos");
  const [pag, setPag] = useState(1);
  const lista = estado === "vacio" ? [] : pqrsIniciales;

  const filas = lista
    .filter((p) => (mostrar === "por-responder" ? pendiente(p) : mostrar === "respondidas" ? p.estado === "respondida" : mostrar === "cerradas" ? p.estado === "cerrada" : true))
    .filter((p) => filtro === "todos" || (pendiente(p) && plazo(p).estado === filtro))
    // Por antigüedad: la más vieja arriba.
    .toSorted((a, b) => a.creada.localeCompare(b.creada));
  const vencidas = lista.filter((p) => pendiente(p) && plazo(p).estado === "vencida").length;

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/administradora/pqrs" />;

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/pqrs" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar las PQRS.
      </Banner>
    );

  return (
    <>
      {/* Punto 6: siete opciones en dos criterios van en «Filtrar», en la misma línea del aviso de vencidas. */}
      <BarraLista
        alinear="centro"
        filtro={
          <Filtrar
            grupos={[
              { label: "Mostrar", options: opcionesMostrar, value: mostrar, porDefecto: "por-responder", onChange: (v) => { setMostrar(v as Mostrar); setPag(1); } },
              { label: "Plazo", options: opcionesPlazo, value: filtro, porDefecto: "todos", onChange: (v) => { setFiltro(v as FiltroPlazo); setPag(1); } },
            ]}
          />
        }
      >
        {vencidas > 0 && estado === "normal" && (
          <Banner tone="error">
            {vencidas === 1 ? "1 PQRS se venció" : `${vencidas} PQRS se vencieron`}. Respóndelas primero.
          </Banner>
        )}
      </BarraLista>
      <DataTable
        caption="Bandeja de PQRS, de la más antigua a la más reciente"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(p) => p.id}
        loading={estado === "cargando"}
        rowHref={(p) => `/administradora/pqrs/detalle?id=${p.id}`}
        actions={(p) => (
          <ButtonLink href={`/administradora/pqrs/detalle?id=${p.id}`} size="sm" variant="ghost">
            {pendiente(p) ? "Responder" : "Ver"} <span className="sr-only">{p.numero}</span>
          </ButtonLink>
        )}
        empty={
          mostrar === "por-responder" && filtro === "todos" ? (
            <EmptyState title="Nada por responder" description="Las PQRS nuevas y las reabiertas llegan aquí." />
          ) : (
            <EmptyState title="No hay PQRS con ese filtro" />
          )
        }
      />
      <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={setPag} label="Páginas de PQRS" />
    </>
  );
}
