"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tag } from "@/components/ui/Status";
import { fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyPqrsList } from "@/modules/pqrs/hooks/usePqrs";
import {
  categoriaDe,
  estadoDe,
  tipoDe,
  type PqrsRow,
} from "@/modules/pqrs/types";
import { textoCategoria, textoEstado, textoTipo } from "./datos";

const POR_PAGINA = 20;

function queSigue(p: PqrsRow): string {
  if (p.status === "received") return "La administración la revisa";
  if (p.status === "inProgress") return "La administración está en eso";
  if (p.status === "answered" && p.autoCloseOn)
    return `Revisa la respuesta. Se cierra sola el ${fechaCorta(p.autoCloseOn)}`;
  return "";
}

const columnas: Column<PqrsRow>[] = [
  {
    key: "que",
    header: "PQRS",
    mobile: "title",
    render: (p) =>
      `${textoTipo[tipoDe[p.type]]} de ${textoCategoria[categoriaDe[p.category]].toLowerCase()}`,
  },
  {
    key: "estado",
    header: "Estado",
    mobile: "status",
    render: (p) => (
      <Tag tone={p.status === "answered" ? "aviso" : undefined}>
        {textoEstado[estadoDe[p.status]]}
      </Tag>
    ),
  },
  { key: "numero", header: "Número", render: (p) => p.number },
  { key: "fecha", header: "Radicada", render: (p) => fechaCorta(p.createdAt) },
  { key: "sigue", header: "Qué sigue", render: queSigue },
];

/** C5 Mis PQRS con la API: primero lo que necesita algo del residente, luego lo abierto y al final lo cerrado. */
export function MisPqrsApi({ aviso }: { aviso?: string }) {
  const listo = useRequireSession();
  const q = useMyPqrsList(listo);
  const [pag, setPag] = useState(1);
  const filas = q.data ?? [];

  if (q.isError && !q.data)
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
        No pudimos cargar tus PQRS. Revisa tu conexión e intenta de nuevo.
      </Banner>
    );

  return (
    <>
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
      <DataTable
        layout="cards"
        caption="Mis PQRS"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(p) => p.id}
        loading={!q.data}
        rowHref={(p) => `/residente/pqrs/detalle?id=${p.id}`}
        actions={(p) => (
          <ButtonLink
            href={`/residente/pqrs/detalle?id=${p.id}`}
            size="sm"
            variant="ghost"
          >
            Ver <span className="sr-only">{p.number}</span>
          </ButtonLink>
        )}
        empty={
          <EmptyState
            title="No has creado PQRS"
            description="Peticiones, quejas, reclamos o sugerencias para la administración. Solo las ven tú y la administración."
          />
        }
      />
      <Pagination
        page={pag}
        pageSize={POR_PAGINA}
        total={filas.length}
        onChange={setPag}
        label="Páginas de PQRS"
      />
    </>
  );
}
