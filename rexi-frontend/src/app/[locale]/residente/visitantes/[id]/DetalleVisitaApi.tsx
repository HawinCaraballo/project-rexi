"use client";

import { useState, type ReactNode } from "react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/DataTable";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useChangeVisit, useVisit, useVisitorRules } from "@/modules/visitors/hooks/useVisits";
import type { ApiError } from "@/types/api";
import { aEstadoQR, aVisita, hoyBogota } from "../visitas-api";
import { QrVisita } from "./QrVisita";

/**
 * C4 QR de la visita contra la API (CU-1.04.04 a .06). Un id viejo o ajeno responde 404: «Esta visita ya no existe».
 * Dato pendiente: el dibujo del QR sigue siendo la muestra del prototipo hasta elegir la librería, y el pase público
 * `/v/<código>` aún no existe.
 */
export function DetalleVisitaApi({ id, nuevo, titulo, noExiste }: { id: string; nuevo: boolean; titulo: ReactNode; noExiste: ReactNode }) {
  const listo = useRequireSession();
  const q = useVisit(listo, id);
  const reglas = useVisitorRules(listo);
  const cambiar = useChangeVisit(id);
  // La hora de cuando se abrió la pantalla, para las opciones de «Extender» (no cambia en cada render).
  const [ahora] = useState(() => Date.now());

  if ((q.error as ApiError | null)?.status === 404) return noExiste;
  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No pudimos cargar la visita. Revisa tu conexión e intenta de nuevo.
      </Banner>
    );
  if (!q.data)
    return (
      <div aria-busy="true" className="flex flex-col items-center gap-4 rounded-lg bg-surface shadow-card p-card">
        <span className="sr-only">Cargando la visita</span>
        <Skeleton className="size-56" />
        <Skeleton className="h-6 w-32" />
      </div>
    );

  const v = q.data;
  const ok = (p: Promise<unknown>) => p.then(() => true, () => false);
  return (
    <>
      {titulo}
      <QrVisita
        visita={aVisita(v)}
        nuevo={nuevo}
        api={{
          estado: aEstadoQR[v.status],
          hoy: hoyBogota(),
          ahora,
          maxHoras: reglas.data?.maxHours ?? 24,
          // Dato pendiente: el dominio del pase público; mientras tanto, el de la app.
          enlace: `${window.location.origin}/v/${v.shortCode}`,
          cancelar: () => ok(cambiar.mutateAsync({ cancel: true })),
          extender: (fin) => ok(cambiar.mutateAsync({ endsAt: fin })),
        }}
      />
    </>
  );
}
