"use client";

import { useState } from "react";
import { FilePdf } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Skeleton } from "@/components/ui/DataTable";
import { NoExiste } from "@/components/ui/Estados";
import { isApiError } from "@/lib/apiErrors";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyAnnouncement } from "@/modules/announcements/hooks/useAnnouncements";
import { announcementService } from "@/modules/announcements/services/announcementService";
import { WITHDRAWN_CODE } from "@/modules/announcements/types";
import { PageTitle, Panel } from "@/app/_wireframes/Shell";

/** C5 Detalle del comunicado con la API: abrirlo cuenta como leído; uno retirado explica que se retiró. */
export function DetalleApi({ id }: { id: string }) {
  const listo = useRequireSession();
  const q = useMyAnnouncement(listo ? id : null);
  const [descarga, setDescarga] = useState(false);

  if (q.isError && !q.data) {
    const e = q.error;
    if (isApiError(e) && e.status === 404)
      return (e as { code?: string }).code === WITHDRAWN_CODE ? (
        <Banner
          tone="info"
          action={
            <ButtonLink
              href="/residente/comunicados"
              size="sm"
              variant="secondary"
            >
              Ver comunicados
            </ButtonLink>
          }
        >
          Este comunicado ya no está disponible. La administración lo retiró.
        </Banner>
      ) : (
        <NoExiste
          titulo="Este comunicado no existe"
          descripcion="El enlace es viejo o está incompleto."
          volver="/residente/comunicados"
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
        No pudimos cargar el comunicado. Revisa tu conexión e intenta de nuevo.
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

  return (
    <>
      <PageTitle
        title={c.title}
        description={`${fechaCorta(c.date)}, ${horaCorta(c.date)}${c.edited ? " | Editado" : ""}`}
      />
      {descarga && (
        <Banner tone="error">
          No pudimos descargar el adjunto. Revisa tu conexión e intenta de
          nuevo.
        </Banner>
      )}
      <Panel>
        <article className="flex max-w-reading flex-col gap-4">
          <p className="whitespace-pre-line type-body">{c.body}</p>
          {c.attachment && (
            <button
              type="button"
              onClick={() => {
                setDescarga(false);
                announcementService
                  .myAttachment(c.id, c.attachment!)
                  .catch(() => setDescarga(true));
              }}
              className="inline-flex min-h-target items-center gap-2 self-start rounded-md type-label text-primary underline underline-offset-4 hover:bg-surface-hover active:bg-primary-tint"
            >
              <FilePdf size={20} aria-hidden />
              {c.attachment}
            </button>
          )}
        </article>
      </Panel>
      {/* F8: sin comentarios. La conversación va por PQRS. */}
      <p className="flex flex-wrap items-center gap-x-4 gap-y-2 type-body-sm text-text-secondary">
        ¿Tienes una pregunta sobre este comunicado?
        <ButtonLink href="/residente/pqrs/nueva" size="sm" variant="secondary">
          Crear PQRS
        </ButtonLink>
      </p>
    </>
  );
}
