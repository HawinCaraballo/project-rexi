"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tabs } from "@/components/ui/Tabs";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useAnnouncements } from "@/modules/announcements/hooks/useAnnouncements";
import type {
  AnnouncementRow,
  AnnouncementStatus,
} from "@/modules/announcements/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { Fijo } from "./Fijo";

const POR_PAGINA = 20;

const hoy = () =>
  new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" });

/** Fijo arriba en Inicio mientras no pase su fecha. */
export const esImportanteApi = (c: { importantUntil: string | null }) =>
  Boolean(c.importantUntil && c.importantUntil >= hoy());

const columnas = (vista: AnnouncementStatus): Column<AnnouncementRow>[] => [
  {
    key: "titulo",
    header: "Comunicado",
    mobile: "title",
    render: (c) => (
      <span className="inline-flex items-center gap-2">
        {esImportanteApi(c) && vista === "published" && (
          <Fijo hasta={c.importantUntil!} />
        )}
        {c.title}
        {c.edited && (
          <span className="type-caption text-text-tertiary">Editado</span>
        )}
      </span>
    ),
  },
  {
    key: "fecha",
    header: vista === "scheduled" ? "Se publica" : "Publicado",
    mobile: "status",
    render: (c) => `${fechaCorta(c.date)}, ${horaCorta(c.date)}`,
  },
  { key: "audiencia", header: "Para", render: (c) => c.audience },
  ...(vista === "published"
    ? [
        {
          key: "leido",
          header: "Lo leyeron",
          numeric: true,
          render: (c: AnnouncementRow) => `${c.read} de ${c.recipients}`,
        } satisfies Column<AnnouncementRow>,
      ]
    : []),
];

/** A6 Comunicados con la API (CU-1.08.03). */
export function ComunicadosApi({
  aviso,
  vistaInicial = "published",
}: {
  aviso?: string;
  vistaInicial?: AnnouncementStatus;
}) {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const q = useAnnouncements(listo ? complexId : null);
  const [vista, setVista] = useState<AnnouncementStatus>(vistaInicial);
  const [pag, setPag] = useState(1);
  const filas = (q.data ?? [])
    .filter((c) => c.status === vista)
    .toSorted((a, b) =>
      vista === "scheduled"
        ? a.date.localeCompare(b.date)
        : b.date.localeCompare(a.date),
    );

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
        No pudimos cargar los comunicados.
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
      <Tabs
        label="Vista"
        options={[
          { value: "published", label: "Publicados" },
          { value: "scheduled", label: "Programados" },
          { value: "withdrawn", label: "Retirados" },
        ]}
        value={vista}
        onChange={(v) => {
          setVista(v as AnnouncementStatus);
          setPag(1);
        }}
      >
        <DataTable
          caption={
            vista === "published"
              ? "Comunicados publicados"
              : vista === "scheduled"
                ? "Comunicados programados"
                : "Comunicados retirados"
          }
          columns={columnas(vista)}
          rows={pagina(filas, pag, POR_PAGINA)}
          rowKey={(c) => c.id}
          loading={!q.data}
          rowHref={(c) => `/administradora/comunicados/detalle?id=${c.id}`}
          actions={(c) => (
            <ButtonLink
              href={`/administradora/comunicados/detalle?id=${c.id}`}
              size="sm"
              variant="ghost"
            >
              Ver <span className="sr-only">{c.title}</span>
            </ButtonLink>
          )}
          empty={
            vista === "published" ? (
              <EmptyState
                title="Aún no hay comunicados"
                description="Con «Nuevo comunicado» avisas a todo el conjunto, a una torre o a unidades puntuales."
              />
            ) : (
              <EmptyState
                title={
                  vista === "scheduled"
                    ? "No hay comunicados programados"
                    : "No hay comunicados retirados"
                }
              />
            )
          }
        />
        <Pagination
          page={pag}
          pageSize={POR_PAGINA}
          total={q.data ? filas.length : 0}
          onChange={setPag}
          label="Páginas de comunicados"
        />
      </Tabs>
    </>
  );
}
