"use client";

import { CheckCircle } from "@phosphor-icons/react";
import { useState } from "react";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { Tag } from "@/components/ui/Status";
import { fechaCorta } from "@/lib/fechas";
import { MI_UNIDAD } from "../reservas/datos";
import { cierreAutomatico, pqrsIniciales, textoCategoria, textoEstado, textoTipo, type Pqrs } from "./datos";

const POR_PAGINA = 20;

function queSigue(p: Pqrs): string {
  if (p.estado === "recibida") return "La administración la revisa";
  if (p.estado === "en_tramite") return "La administración está en eso";
  if (p.estado === "respondida") return `Revisa la respuesta. Se cierra sola el ${fechaCorta(cierreAutomatico(p)!)}`;
  // Cerrada: no sigue nada, así que la celda queda vacía (y en celular el dato no se muestra).
  return "";
}

const columnas: Column<Pqrs>[] = [
  { key: "que", header: "PQRS", mobile: "title", render: (p) => `${textoTipo[p.tipo]} de ${textoCategoria[p.categoria].toLowerCase()}` },
  { key: "estado", header: "Estado", mobile: "status", render: (p) => <Tag tone={p.estado === "respondida" ? "aviso" : undefined}>{textoEstado[p.estado]}</Tag> },
  { key: "numero", header: "Número", render: (p) => p.numero },
  { key: "fecha", header: "Radicada", render: (p) => fechaCorta(p.creada) },
  { key: "sigue", header: "Qué sigue", render: queSigue },
];

export function MisPqrs({ estado, aviso }: { estado: string; aviso?: string }) {
  const [pag, setPag] = useState(1);
  const filas = (estado === "vacio" ? [] : pqrsIniciales.filter((p) => p.unidadId === MI_UNIDAD))
    // Primero lo que necesita algo del residente, luego lo abierto, al final lo cerrado.
    .toSorted((a, b) => orden(a) - orden(b) || b.creada.localeCompare(a.creada));

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/residente/pqrs" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar tus PQRS.
      </Banner>
    );
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/residente/pqrs" />;

  return (
    <>
      {estado === "sin-conexion" && <SinConexion />}
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}
      <DataTable layout="cards"
        caption="Mis PQRS"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(p) => p.id}
        loading={estado === "cargando"}
        rowHref={(p) => `/residente/pqrs/detalle?id=${p.id}`}
        actions={(p) => (
          <ButtonLink href={`/residente/pqrs/detalle?id=${p.id}`} size="sm" variant="ghost">
            Ver <span className="sr-only">{p.numero}</span>
          </ButtonLink>
        )}
        empty={<EmptyState title="No has creado PQRS" description="Peticiones, quejas, reclamos o sugerencias para la administración. Solo las ven tú y la administración." />}
      />
      <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={setPag} label="Páginas de PQRS" />
    </>
  );
}

const orden = (p: Pqrs) => ({ respondida: 0, recibida: 1, en_tramite: 1, cerrada: 2 })[p.estado];
