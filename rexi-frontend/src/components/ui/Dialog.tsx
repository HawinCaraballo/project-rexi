"use client";

import type { ReactNode } from "react";
import * as D from "@radix-ui/react-dialog";
import { X } from "@phosphor-icons/react";
import { cx } from "@/lib/format";

/**
 * Diálogo. Celular: hoja inferior a todo el ancho. Tablet y escritorio: centrado, máximo 480 px.
 * Radix atrapa el foco, cierra con Esc y devuelve el foco al botón que lo abrió.
 * `footer` queda fijo abajo y el contenido se desplaza. La acción principal va PRIMERO (orden de foco = orden visual):
 * arriba en celular y a la izquierda desde tablet.
 * En diálogos con formulario, el botón de enviar del pie usa `type="submit"` y `form={id}` del formulario.
 * Máximo 2 botones en `footer` (principal + secundaria). Una acción destructiva aparte (Rechazar, Eliminar) va en
 * `destructive`: botón rojo sin borde, al final en celular y en el extremo derecho desde tablet, lejos de la principal.
 * El pie baja de línea antes de salirse de la caja.
 */
export function Dialog({
  trigger,
  title,
  description,
  children,
  footer,
  destructive,
  open,
  onOpenChange,
}: {
  trigger?: ReactNode;
  title: string;
  description?: string;
  children?: ReactNode;
  footer?: ReactNode;
  /** Acción destructiva aparte del pie (va lejos de la principal). */
  destructive?: ReactNode;
  open?: boolean;
  onOpenChange?: (o: boolean) => void;
}) {
  return (
    <D.Root open={open} onOpenChange={onOpenChange}>
      {trigger && <D.Trigger asChild>{trigger}</D.Trigger>}
      <D.Portal>
        <D.Overlay
          className={cx(
            "fixed inset-0 z-(--z-overlay) bg-scrim",
            "data-[state=open]:animate-[fade-in_var(--duration-base)_var(--ease-enter)]",
            "data-[state=closed]:animate-[fade-out_var(--duration-base)_var(--ease-exit)]",
          )}
        />
        <D.Content
          // Sin descripción no se repite el título: Radix pide desligarla explícitamente.
          {...(description ? {} : { "aria-describedby": undefined })}
          className={cx(
            "fixed z-(--z-dialog) flex max-h-[90dvh] flex-col bg-surface shadow-floating focus:outline-none",
            "inset-x-0 bottom-0 rounded-t-lg",
            "data-[state=open]:animate-[sheet-in_var(--duration-slow)_var(--ease-enter)]",
            "data-[state=closed]:animate-[sheet-out_var(--duration-base)_var(--ease-exit)]",
            "tablet:inset-x-auto tablet:bottom-auto tablet:top-1/2 tablet:left-1/2 tablet:w-full tablet:max-w-dialog tablet:-translate-x-1/2 tablet:-translate-y-1/2 tablet:rounded-lg",
            "tablet:data-[state=open]:animate-[dialog-in_var(--duration-base)_var(--ease-enter)]",
            "tablet:data-[state=closed]:animate-[dialog-out_var(--duration-base)_var(--ease-exit)]",
          )}
        >
          <div className={cx("flex min-h-0 flex-col gap-4 overflow-y-auto p-4 tablet:p-6", !footer && "pb-[max(16px,env(safe-area-inset-bottom))]")}>
            <div className="flex items-start gap-4 pr-12">
              <div className="flex flex-col gap-1">
                <D.Title className="type-title-3">{title}</D.Title>
                {description && <D.Description className="type-body-sm text-text-secondary">{description}</D.Description>}
              </div>
            </div>
            {children}
          </div>
          {/* Pie fijo: las acciones siempre a la vista aunque el contenido se desplace. */}
          {footer && (
            <div className="flex shrink-0 flex-col gap-2 border-t-2 border-divider px-4 pt-4 pb-[max(16px,env(safe-area-inset-bottom))] tablet:flex-row tablet:flex-wrap tablet:gap-4 tablet:px-6 tablet:pb-6 [&>*]:w-full tablet:[&>*]:w-auto">
              {footer}
              {destructive && <div className="flex tablet:ms-auto [&>*]:w-full tablet:[&>*]:w-auto">{destructive}</div>}
            </div>
          )}
          {/* Va al final para que el foco inicial caiga en el primer campo, no en Cerrar. */}
          <D.Close
            aria-label="Cerrar"
            className="absolute top-2 right-2 inline-flex size-control-md items-center justify-center rounded-md text-text-secondary hover:bg-surface-hover active:bg-primary-tint tablet:top-4 tablet:right-4"
          >
            <X size={20} aria-hidden />
          </D.Close>
        </D.Content>
      </D.Portal>
    </D.Root>
  );
}

export const DialogClose = D.Close;
