"use client";

import { useState } from "react";
import { PushPin } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { fechaCorta } from "@/lib/fechas";
import { comunicadosPara, esImportante, type Comunicado } from "../../administradora/comunicados/datos";

const POR_PAGINA = 20;

export function Comunicados({ yo, estado }: { yo: string; estado: string }) {
  const [pag, setPag] = useState(1);
  const lista = estado === "vacio" ? [] : comunicadosPara(yo);
  // Los importantes vigentes van primero.
  const filas = [...lista.filter(esImportante), ...lista.filter((c) => !esImportante(c))];

  const columnas: Column<Comunicado>[] = [
    {
      key: "titulo",
      header: "Comunicado",
      mobile: "title",
      render: (c) => (
        <span className="inline-flex items-center gap-2">
          {/* Sin leer: punto azul noche de 8 px y semibold. Leído: regular, con el mismo espacio para que los títulos alineen. */}
          <span aria-hidden className={c.leidoPor.includes(yo) ? "size-2 shrink-0" : "size-2 shrink-0 rounded-full bg-primary"} />
          {esImportante(c) && (
            <>
              <PushPin size={16} weight="fill" aria-hidden className="shrink-0 text-tertiary" />
              <span className="sr-only">Importante:</span>
            </>
          )}
          <span className={c.leidoPor.includes(yo) ? undefined : "font-semibold"}>{c.titulo}</span>
          {!c.leidoPor.includes(yo) && <span className="sr-only">(sin leer)</span>}
        </span>
      ),
    },
    { key: "fecha", header: "Fecha", render: (c) => `${fechaCorta(c.fecha)}${c.editado ? " | Editado" : ""}` },
  ];

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/residente/comunicados" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar los comunicados.
      </Banner>
    );
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/residente/comunicados" />;

  return (
    <>
      {estado === "sin-conexion" && <SinConexion />}
      <DataTable layout="cards"
        caption="Comunicados de la administración"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(c) => c.id}
        loading={estado === "cargando"}
        rowHref={(c) => `/residente/comunicados/detalle?id=${c.id}`}
        actions={(c) => (
          <ButtonLink href={`/residente/comunicados/detalle?id=${c.id}`} size="sm" variant="ghost">
            Leer <span className="sr-only">{c.titulo}</span>
          </ButtonLink>
        )}
        empty={<EmptyState title="Aún no hay comunicados" description="Cuando la administración publique uno, te llega una notificación." />}
      />
      <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={setPag} label="Páginas de comunicados" />
    </>
  );
}
