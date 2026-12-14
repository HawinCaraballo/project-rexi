"use client";

import { useEffect, useState } from "react";
import { CheckCircle, Info, WarningCircle, X } from "@phosphor-icons/react";
import { cx } from "@/lib/format";

export type ToastTono = "exito" | "error" | "info";

const tonos: Record<ToastTono, { Icono: typeof CheckCircle; color: string }> = {
  exito: { Icono: CheckCircle, color: "text-secondary-tint" },
  error: { Icono: WarningCircle, color: "text-danger-tint" },
  info: { Icono: Info, color: "text-primary-tint" },
};

/**
 * Aviso flotante (punto 14). Éxito e información se van solos a los 8 s y se pausan con el puntero, el foco o el dedo.
 * El error no se va solo: se cierra con «Cerrar» y se anuncia como alerta. Una acción opcional («Deshacer», «Ver»).
 * Texto: el hecho en pasado y corto (contenido.md › Éxito). Celular: arriba, a todo el ancho, para no tapar la barra
 * de acciones fija; desde tablet, abajo a la derecha. La región de anuncio está siempre montada.
 */
export function Toast({
  open,
  message,
  tone = "exito",
  action,
  onClose,
  duracion = 8000,
}: {
  open: boolean;
  message: string;
  tone?: ToastTono;
  action?: { label: string; onClick: () => void };
  onClose: () => void;
  /** Milisegundos. Portería usa 10 000: el vigilante atiende a la vez la reja y el celular. */
  duracion?: number;
}) {
  const [paused, setPaused] = useState(false);
  const fijo = tone === "error";
  useEffect(() => {
    if (!open || paused || fijo) return;
    const t = setTimeout(onClose, duracion);
    return () => clearTimeout(t);
  }, [open, paused, fijo, onClose, duracion]);
  const { Icono, color } = tonos[tone];
  return (
    <div role={fijo ? "alert" : "status"} aria-live={fijo ? "assertive" : "polite"} className="contents">
      {open && (
        <div
          data-surface="dark"
          onMouseEnter={() => setPaused(true)}
          onMouseLeave={() => setPaused(false)}
          onFocus={() => setPaused(true)}
          onBlur={() => setPaused(false)}
          onTouchStart={() => setPaused(true)}
          onTouchEnd={() => setPaused(false)}
          onTouchCancel={() => setPaused(false)}
          className="fixed inset-x-4 top-[max(16px,env(safe-area-inset-top))] z-(--z-toast) flex items-center gap-3 rounded-md bg-text py-2 pr-2 pl-4 type-body-sm text-white shadow-floating animate-[toast-in_var(--duration-base)_var(--ease-enter)] tablet:inset-x-auto tablet:top-auto tablet:right-8 tablet:bottom-8 tablet:max-w-dialog"
        >
          <Icono size={20} weight="fill" aria-hidden className={cx("shrink-0", color)} />
          <span className="min-w-0 flex-1">{message}</span>
          {action && (
            <button
              type="button"
              onClick={action.onClick}
              className="h-control-md shrink-0 rounded-md px-3 type-label underline underline-offset-2 hover:bg-white/10 active:bg-white/20"
            >
              {action.label}
            </button>
          )}
          {fijo && (
            <button
              type="button"
              onClick={onClose}
              aria-label="Cerrar"
              className="inline-flex size-control-md shrink-0 items-center justify-center rounded-md hover:bg-white/10 active:bg-white/20"
            >
              <X size={20} aria-hidden />
            </button>
          )}
        </div>
      )}
    </div>
  );
}
