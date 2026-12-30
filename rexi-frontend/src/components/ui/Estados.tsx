import type { ReactNode } from "react";
import { WifiSlash } from "@phosphor-icons/react/ssr";
import { Banner } from "./Banner";
import { ButtonLink } from "./ButtonLink";
import { EmptyState } from "./DataTable";

/**
 * Estados compartidos de `02-plan/edge-cases.md` (E1–E9). Un solo texto y un solo aspecto para cada uno,
 * así las pantallas no los resuelven a su manera.
 */

/** Hora de la última copia descargada (dato inventado del prototipo). */
export const HORA_COPIA = "9:40";

/** E4 y E5: sin conexión con datos guardados. Las acciones que escriben se deshabilitan o quedan en cola. */
export function SinConexion({ pendientes, hora = HORA_COPIA, children }: { pendientes?: number; /** Hora de la copia; null si no hay. */ hora?: string | null; children?: ReactNode }) {
  return (
    <div role="status" className="flex animate-[fade-in_var(--duration-base)_var(--ease-enter)] items-start gap-3 rounded-md bg-tertiary-tint px-4 py-3 type-body-sm text-on-tertiary-tint">
      <WifiSlash size={20} aria-hidden className="shrink-0" />
      <p className="flex-1">
        <span className="font-semibold">Sin conexión.</span>{hora && ` Datos de las ${hora}.`}
        {pendientes ? ` ${pendientes === 1 ? "1 registro espera" : `${pendientes} registros esperan`} conexión para enviarse.` : ""}
        {children ? <> {children}</> : null}
      </p>
    </div>
  );
}

/** E2 en lecturas: la consulta tardó demasiado. Se puede reintentar sin riesgo. */
export function TiempoAgotado({ reintentar }: { reintentar: string }) {
  return (
    <Banner
      tone="error"
      action={
        <ButtonLink href={reintentar} size="sm" variant="secondary">
          Reintentar
        </ButtonLink>
      }
    >
      Tardó más de lo normal. Intenta de nuevo en un momento.
    </Banner>
  );
}

/**
 * E2 en acciones que no se deben repetir (invitar, publicar, cambiar propietario…): no sabemos si se guardó.
 * No ofrece reintentar directo, sino revisar primero, para no duplicar.
 */
export function ResultadoIncierto({ revisar, href, etiqueta }: { revisar: string; href: string; etiqueta: string }) {
  return (
    <Banner
      tone="warning"
      live
      action={
        <ButtonLink href={href} size="sm" variant="secondary">
          {etiqueta}
        </ButtonLink>
      }
    >
      No sabemos si se guardó. Revisa {revisar} antes de intentarlo de nuevo.
    </Banner>
  );
}

/** E1: la acción falló. Va dentro del diálogo o sobre la barra de acciones; los datos se conservan. */
export function ErrorAccion({ que, children }: { que: string; children?: ReactNode }) {
  return (
    <Banner tone="error">
      No se pudo {que}. Tus datos siguen aquí, intenta de nuevo.
      {children ? <> {children}</> : null}
    </Banner>
  );
}

/** E8: el recurso del enlace ya no existe. */
export function NoExiste({ titulo, descripcion, volver, etiqueta }: { titulo: string; descripcion?: string; volver: string; etiqueta: string }) {
  return (
    <div className="rounded-lg bg-surface shadow-card px-card py-12">
      <EmptyState
        title={titulo}
        description={descripcion}
        action={
          <ButtonLink href={volver} variant="secondary">
            {etiqueta}
          </ButtonLink>
        }
      />
    </div>
  );
}

/** E3: trabajo largo con avance (importar, enviar recibos, generar el PDF). */
export function Progreso({ texto, actual, total }: { texto: string; actual: number; total: number }) {
  const pct = Math.round((actual / total) * 100);
  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-baseline justify-between gap-4 type-body-sm">
        <span>{texto}</span>
        <span key={actual} className="animate-[fade-in_var(--duration-fast)_var(--ease-enter)] tabular-nums text-text-secondary">
          {actual.toLocaleString("es-CO")} de {total.toLocaleString("es-CO")}
        </span>
      </div>
      <div role="progressbar" aria-label={texto} aria-valuemin={0} aria-valuemax={total} aria-valuenow={actual} className="h-2 overflow-hidden rounded-full bg-divider">
        <div className="h-full rounded-full bg-primary transition-[width] duration-(--duration-base) ease-standard" style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
}
