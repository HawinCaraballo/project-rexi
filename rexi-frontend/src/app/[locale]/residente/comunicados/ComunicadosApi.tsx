"use client";

import { useState } from "react";
import { PushPin } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyAnnouncements } from "@/modules/announcements/hooks/useAnnouncements";
import type { MyAnnouncement } from "@/modules/announcements/types";
import { esImportanteApi } from "../../administradora/comunicados/ComunicadosApi";

const POR_PAGINA = 20;

const columnas: Column<MyAnnouncement>[] = [
  {
    key: "titulo",
    header: "Comunicado",
    mobile: "title",
    render: (c) => (
      <span className="inline-flex items-center gap-2">
        {/* Sin leer: punto azul noche de 8 px y semibold. Leído: regular, con el mismo espacio para que los títulos alineen. */}
        <span
          aria-hidden
          className={
            c.read
              ? "size-2 shrink-0"
              : "size-2 shrink-0 rounded-full bg-primary"
          }
        />
        {esImportanteApi(c) && (
          <>
            <PushPin
              size={16}
              weight="fill"
              aria-hidden
              className="shrink-0 text-tertiary"
            />
            <span className="sr-only">Importante:</span>
          </>
        )}
        <span className={c.read ? undefined : "font-semibold"}>{c.title}</span>
        {!c.read && <span className="sr-only">(sin leer)</span>}
      </span>
    ),
  },
  {
    key: "fecha",
    header: "Fecha",
    render: (c) => `${fechaCorta(c.date)}${c.edited ? " | Editado" : ""}`,
  },
];

/** C5 Comunicados del residente con la API (CU-1.08.04): los importantes vigentes primero. */
export function ComunicadosApi() {
  const listo = useRequireSession();
  const q = useMyAnnouncements(listo);
  const [pag, setPag] = useState(1);
  const lista = q.data ?? [];
  const filas = [
    ...lista.filter(esImportanteApi),
    ...lista.filter((c) => !esImportanteApi(c)),
  ];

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
        No pudimos cargar los comunicados. Revisa tu conexión e intenta de
        nuevo.
      </Banner>
    );

  return (
    <>
      <DataTable
        layout="cards"
        caption="Comunicados de la administración"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(c) => c.id}
        loading={!q.data}
        rowHref={(c) => `/residente/comunicados/detalle?id=${c.id}`}
        actions={(c) => (
          <ButtonLink
            href={`/residente/comunicados/detalle?id=${c.id}`}
            size="sm"
            variant="ghost"
          >
            Leer <span className="sr-only">{c.title}</span>
          </ButtonLink>
        )}
        empty={
          <EmptyState
            title="Aún no hay comunicados"
            description="Cuando la administración publique uno, te llega una notificación."
          />
        }
      />
      <Pagination
        page={pag}
        pageSize={POR_PAGINA}
        total={q.data ? filas.length : 0}
        onChange={setPag}
        label="Páginas de comunicados"
      />
    </>
  );
}
