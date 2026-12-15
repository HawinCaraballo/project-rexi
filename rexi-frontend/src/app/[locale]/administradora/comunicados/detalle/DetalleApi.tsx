"use client";

import { useState } from "react";
import { useRouter } from "@/i18n/navigation";
import { FilePdf, PushPin } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import {
  DataTable,
  EmptyState,
  Skeleton,
  type Column,
} from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { ErrorAccion, NoExiste } from "@/components/ui/Estados";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { isApiError } from "@/lib/apiErrors";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import {
  useAnnouncement,
  useWithdrawAnnouncement,
} from "@/modules/announcements/hooks/useAnnouncements";
import { announcementService } from "@/modules/announcements/services/announcementService";
import type { NotReached } from "@/modules/announcements/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { esImportanteApi } from "../ComunicadosApi";

const POR_PAGINA = 20;

const columnas: Column<NotReached>[] = [
  { key: "unidad", header: "Unidad", mobile: "title", render: (r) => r.unit },
  {
    key: "cuenta",
    header: "Cuenta",
    mobile: "status",
    render: (r) => r.account,
  },
  { key: "nombre", header: "Residente", render: (r) => r.name },
  { key: "rol", header: "Rol", render: (r) => r.relation },
  { key: "telefono", header: "Teléfono", render: (r) => r.phone },
];

const textoEstado = {
  published: "Publicado",
  scheduled: "Programado",
  withdrawn: "Retirado",
} as const;

/** A6 Detalle del comunicado con la API (CU-1.08.02 y .03). */
export function DetalleApi({ id }: { id: string }) {
  const router = useRouter();
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const q = useAnnouncement(listo ? complexId : null, id);
  const retirarM = useWithdrawAnnouncement(complexId);
  const [confirmar, setConfirmar] = useState(false);
  const [pag, setPag] = useState(1);
  /** E1: retirar o cancelar falló. Con 409 o 404 se muestra lo que dice el servidor; si no, el error genérico. */
  const [falla, setFalla] = useState<string | true | null>(null);
  const [descarga, setDescarga] = useState(false);

  if (q.isError && !q.data) {
    if (isApiError(q.error) && q.error.status === 404)
      return (
        <NoExiste
          titulo="Este comunicado no existe"
          descripcion="El enlace es viejo o el comunicado se canceló."
          volver="/administradora/comunicados"
          etiqueta="Ver comunicados"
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
        No pudimos cargar el comunicado.
      </Banner>
    );
  }
  const c = q.data;
  if (!c)
    return (
      <div aria-busy="true" className="flex flex-col gap-4">
        <span className="sr-only">Cargando comunicado</span>
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="h-32 w-full" />
      </div>
    );

  const programado = c.status === "scheduled";

  function accion() {
    setFalla(null);
    retirarM.mutate(
      { id, scheduled: programado },
      {
        onSuccess: () =>
          router.push(
            `/administradora/comunicados?hecho=${programado ? "cancelado" : "retirado"}`,
          ),
        onError: (e) =>
          setFalla(
            isApiError(e) && (e.status === 409 || e.status === 404)
              ? e.title
              : true,
          ),
      },
    );
  }

  return (
    <>
      <PageTitle
        title={c.title}
        aside={
          c.status !== "withdrawn" ? (
            <div className="flex flex-wrap gap-2">
              <ButtonLink
                href={`/administradora/comunicados/nuevo?id=${c.id}`}
                variant="secondary"
              >
                Editar
              </ButtonLink>
              <Button
                variant="danger-outline"
                onClick={() => setConfirmar(true)}
              >
                {programado ? "Cancelar programación" : "Retirar"}
              </Button>
            </div>
          ) : undefined
        }
      />
      {c.status === "withdrawn" && (
        <Banner tone="info">
          Retirado. Los residentes ya no lo ven; aquí queda lo que se publicó.
        </Banner>
      )}
      {descarga && (
        <Banner tone="error">
          No se pudo descargar el adjunto. Revisa la conexión e intenta de
          nuevo.
        </Banner>
      )}

      <Panel>
        <dl
          className={
            c.status === "published"
              ? "grid grid-cols-2 gap-4 tablet:grid-cols-3 desktop:grid-cols-5"
              : "grid grid-cols-2 gap-4 tablet:grid-cols-4"
          }
        >
          <Datum label="Estado">
            {c.edited
              ? `${textoEstado[c.status]}, editado`
              : textoEstado[c.status]}
          </Datum>
          <Datum
            label={programado ? "Se publica" : "Publicado"}
            numeric
          >{`${fechaCorta(c.date)}, ${horaCorta(c.date)}`}</Datum>
          <Datum label="Para">{c.audience}</Datum>
          <Datum label="Por">{c.author}</Datum>
          {c.status === "published" && (
            <Datum label="Lo leyeron" numeric>
              {c.read} de {c.recipients}
            </Datum>
          )}
        </dl>
        {esImportanteApi(c) && (
          <p className="flex items-center gap-2 type-body-sm text-text-secondary">
            <PushPin size={16} aria-hidden className="shrink-0 text-primary" />
            Importante, fijo en Inicio hasta el {fechaCorta(c.importantUntil!)}
          </p>
        )}
        <p className="max-w-reading whitespace-pre-line type-body">{c.body}</p>
        {c.attachment && (
          <button
            type="button"
            onClick={() => {
              setDescarga(false);
              announcementService
                .attachment(complexId!, c.id, c.attachment!)
                .catch(() => setDescarga(true));
            }}
            className="inline-flex min-h-target items-center gap-2 self-start rounded-md type-label text-primary underline underline-offset-4 hover:bg-surface-hover active:bg-primary-tint"
          >
            <FilePdf size={20} aria-hidden />
            {c.attachment}
          </button>
        )}
      </Panel>

      {c.status !== "withdrawn" && (
        <section
          aria-labelledby="no-alcanzados"
          className="flex flex-col gap-4"
        >
          <div className="flex flex-col gap-1">
            <h2 id="no-alcanzados" className="type-title-3">
              {programado ? "No lo van a recibir" : "No lo recibieron"}
            </h2>
            <p className="type-body-sm text-text-secondary">
              No tienen cuenta activa. Avísales por otro medio.
            </p>
          </div>
          <DataTable
            caption="Residentes sin cuenta activa en la audiencia"
            columns={columnas}
            rows={pagina(c.notReached, pag, POR_PAGINA)}
            rowKey={(r) => r.residentId}
            empty={
              <EmptyState
                title="Todos tienen cuenta activa"
                description="Lo reciben todos los residentes de la audiencia."
              />
            }
          />
          <Pagination
            page={pag}
            pageSize={POR_PAGINA}
            total={c.notReached.length}
            onChange={setPag}
            label="Páginas de no alcanzados"
          />
        </section>
      )}

      <Dialog
        open={confirmar}
        onOpenChange={(o) => {
          setConfirmar(o);
          setFalla(null);
        }}
        title={
          programado ? "¿Cancelar la programación?" : `¿Retirar «${c.title}»?`
        }
        description={
          programado
            ? "No se publicará. Puedes crearlo de nuevo cuando quieras."
            : "Los residentes dejan de verlo. No se borra, queda en «Retirados»."
        }
        footer={
          <>
            <Button
              variant="danger"
              loading={retirarM.isPending}
              onClick={accion}
            >
              {programado ? "Cancelar programación" : "Retirar"}
            </Button>
            <Button
              variant="ghost"
              onClick={() => {
                setConfirmar(false);
                setFalla(null);
              }}
            >
              {programado ? "Mantenerla" : "Mantenerlo"}
            </Button>
          </>
        }
      >
        {falla === true ? (
          <ErrorAccion
            que={
              programado ? "cancelar la programación" : "retirar el comunicado"
            }
          />
        ) : falla ? (
          <Banner tone="error">{falla}</Banner>
        ) : null}
      </Dialog>
    </>
  );
}
