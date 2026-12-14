"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { TiempoAgotado } from "@/components/ui/Estados";
import { Tabs } from "@/components/ui/Tabs";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { Fijo } from "./Fijo";
import { alcance, comunicadosIniciales, esImportante, textoAudiencia, type Comunicado, type EstadoComunicado } from "./datos";

const POR_PAGINA = 20;

const columnas = (vista: EstadoComunicado): Column<Comunicado>[] => [
  {
    key: "titulo",
    header: "Comunicado",
    mobile: "title",
    render: (c) => (
      <span className="inline-flex items-center gap-2">
        {esImportante(c) && vista === "publicado" && <Fijo hasta={c.importanteHasta!} />}
        {c.titulo}
        {c.editado && <span className="type-caption text-text-tertiary">Editado</span>}
      </span>
    ),
  },
  {
    key: "fecha",
    header: vista === "programado" ? "Se publica" : "Publicado",
    mobile: "status",
    render: (c) => `${fechaCorta(c.fecha)}, ${horaCorta(c.fecha)}`,
  },
  { key: "audiencia", header: "Para", render: (c) => textoAudiencia(c.audiencia) },
  ...(vista === "publicado"
    ? [{ key: "leido", header: "Lo leyeron", numeric: true, render: (c: Comunicado) => `${c.leidoPor.length} de ${alcance(c.audiencia).alcanzados.length}` } satisfies Column<Comunicado>]
    : []),
];

export function Comunicados({ estado, aviso, vistaInicial = "publicado" }: { estado: string; aviso?: string; vistaInicial?: EstadoComunicado }) {
  const [vista, setVista] = useState<EstadoComunicado>(vistaInicial);
  const [pag, setPag] = useState(1);
  const lista = estado === "vacio" ? [] : comunicadosIniciales;
  const filas = lista.filter((c) => c.estado === vista).toSorted((a, b) => (vista === "programado" ? a.fecha.localeCompare(b.fecha) : b.fecha.localeCompare(a.fecha)));

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/administradora/comunicados" />;

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/comunicados" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar los comunicados.
      </Banner>
    );

  return (
    <>
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}
      <Tabs
        label="Vista"
        options={[
          { value: "publicado", label: "Publicados" },
          { value: "programado", label: "Programados" },
          { value: "retirado", label: "Retirados" },
        ]}
        value={vista}
        onChange={(v) => {
          setVista(v as EstadoComunicado);
          setPag(1);
        }}
      >
      <DataTable
        caption={vista === "publicado" ? "Comunicados publicados" : vista === "programado" ? "Comunicados programados" : "Comunicados retirados"}
        columns={columnas(vista)}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(c) => c.id}
        loading={estado === "cargando"}
        rowHref={(c) => `/administradora/comunicados/detalle?id=${c.id}`}
        actions={(c) => (
          <ButtonLink href={`/administradora/comunicados/detalle?id=${c.id}`} size="sm" variant="ghost">
            Ver <span className="sr-only">{c.titulo}</span>
          </ButtonLink>
        )}
        empty={
          vista === "publicado" ? (
            <EmptyState title="Aún no hay comunicados" description="Con «Nuevo comunicado» avisas a todo el conjunto, a una torre o a unidades puntuales." />
          ) : (
            <EmptyState title={vista === "programado" ? "No hay comunicados programados" : "No hay comunicados retirados"} />
          )
        }
      />
      <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={setPag} label="Páginas de comunicados" />
      </Tabs>
    </>
  );
}
