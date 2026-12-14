"use client";

import { useState } from "react";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { fechaConAnio, horaCorta } from "@/lib/fechas";
import { historialInicial, type Cambio } from "../datos";

const POR_PAGINA = 20;

const columnas: Column<Cambio>[] = [
  { key: "regla", header: "Regla", mobile: "title", render: (c) => c.regla },
  { key: "cambio", header: "Cambio", render: (c) => c.cambio },
  { key: "fecha", header: "Fecha", render: (c) => `${fechaConAnio(c.fecha)}, ${horaCorta(c.fecha)}` },
  { key: "quien", header: "Quién", render: (c) => c.quien },
];

export function Historial({ estado }: { estado: string }) {
  const [pag, setPag] = useState(1);
  const filas = estado === "vacio" ? [] : historialInicial;
  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/reglas/historial" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar el historial.
      </Banner>
    );
  return (
    <div className="flex flex-col gap-4">
      <DataTable
        caption="Cambios de las reglas"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(c) => c.id}
        loading={estado === "cargando"}
        empty={<EmptyState title="Aún no hay cambios" description="Cuando actives o cambies una regla, queda aquí." />}
      />
      <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={setPag} label="Páginas del historial" />
    </div>
  );
}
