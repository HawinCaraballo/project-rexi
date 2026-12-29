"use client";

import * as Menu from "@radix-ui/react-dropdown-menu";
import { DotsThree } from "@phosphor-icons/react";
import { buttonClasses } from "./Button";
import { accionDe } from "./iconos";
import { cx } from "@/lib/format";

export type AccionDeFila = { label: string; onSelect: () => void; destructiva?: boolean };

/**
 * Menú «⋯» de una fila (punto 9): con tres acciones o más, la principal queda a la vista
 * y las demás van aquí. Radix DropdownMenu: flechas, Esc y foco de vuelta al botón.
 * `solo`: el menú es la única acción de la fila; en celular, donde ocupa todo el ancho, dice «Acciones».
 * Cada opción lleva el ícono de su acción (`accionDe`); las que borran o cancelan, en rojo.
 */
export function RowMenu({ que, acciones, solo }: { que: string; acciones: AccionDeFila[]; solo?: boolean }) {
  return (
    <Menu.Root>
      <Menu.Trigger aria-label={`${solo ? "Acciones" : "Más acciones"} de ${que}`} className={buttonClasses({ variant: "ghost", size: "sm", iconOnly: !solo })}>
        <DotsThree size={20} weight="bold" aria-hidden />
        {solo && <span className="tablet:hidden">Acciones</span>}
      </Menu.Trigger>
      <Menu.Portal>
        <Menu.Content align="end" sideOffset={4} className="z-(--z-overlay) flex min-w-48 flex-col gap-1 rounded-md border-2 border-divider bg-surface p-2 shadow-floating">
          {acciones.map((a) => {
            const accion = accionDe(a.label);
            const Icono = accion?.icono;
            const roja = a.destructiva ?? accion?.destructiva;
            return (
              <Menu.Item
                key={a.label}
                onSelect={a.onSelect}
                className={cx(
                  "flex min-h-target cursor-pointer items-center gap-2 rounded-sm px-2 type-body-sm font-semibold outline-none",
                  roja ? "text-danger data-highlighted:bg-danger-tint" : "text-primary data-highlighted:bg-surface-hover",
                )}
              >
                {Icono && <Icono size={16} aria-hidden />}
                {a.label}
              </Menu.Item>
            );
          })}
        </Menu.Content>
      </Menu.Portal>
    </Menu.Root>
  );
}
