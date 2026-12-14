"use client";

import type { ReactNode } from "react";
import * as D from "@radix-ui/react-dialog";
import { X } from "@phosphor-icons/react";
import { cx } from "@/lib/format";

/**
 * Hoja lateral (punto 14): ver o editar el detalle de una fila sin salir de la tabla.
 * Tablet y escritorio: entra por la derecha, a todo el alto, máximo 560 px; la tabla queda detrás con el fondo oscurecido.
 * Celular: hoja inferior, igual que el diálogo. Radix atrapa el foco, Esc cierra y el foco vuelve a la fila.
 * `footer` queda fijo abajo con la acción principal primero. Para confirmar algo corto, usar `Dialog`, no esta hoja.
 */
export function Sheet({
  trigger,
  title,
  description,
  children,
  footer,
  open,
  onOpenChange,
}: {
  trigger?: ReactNode;
  title: string;
  description?: string;
  children?: ReactNode;
  footer?: ReactNode;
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
          {...(description ? {} : { "aria-describedby": undefined })}
          className={cx(
            "fixed z-(--z-dialog) flex flex-col bg-surface shadow-floating focus:outline-none",
            "inset-x-0 bottom-0 max-h-[90dvh] rounded-t-lg",
            "data-[state=open]:animate-[sheet-in_var(--duration-slow)_var(--ease-enter)]",
            "data-[state=closed]:animate-[sheet-out_var(--duration-base)_var(--ease-exit)]",
            "tablet:inset-y-0 tablet:right-0 tablet:left-auto tablet:max-h-none tablet:w-full tablet:max-w-sheet tablet:rounded-none tablet:rounded-l-lg",
            "tablet:data-[state=open]:animate-[side-in_var(--duration-slow)_var(--ease-enter)]",
            "tablet:data-[state=closed]:animate-[side-out_var(--duration-base)_var(--ease-exit)]",
          )}
        >
          <div className={cx("flex min-h-0 flex-1 flex-col gap-4 overflow-y-auto p-4 tablet:p-6", !footer && "pb-[max(16px,env(safe-area-inset-bottom))]")}>
            <div className="flex flex-col gap-1 pr-12">
              <D.Title className="type-title-3">{title}</D.Title>
              {description && <D.Description className="type-body-sm text-text-secondary">{description}</D.Description>}
            </div>
            {children}
          </div>
          {footer && (
            <div className="flex shrink-0 flex-col gap-2 border-t-2 border-divider px-4 pt-4 pb-[max(16px,env(safe-area-inset-bottom))] tablet:flex-row tablet:gap-4 tablet:px-6 tablet:pb-6 [&>*]:w-full tablet:[&>*]:w-auto">
              {footer}
            </div>
          )}
          {/* Va al final para que el foco inicial caiga en el contenido, no en Cerrar. */}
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

export const SheetClose = D.Close;
