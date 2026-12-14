"use client";

import * as Menu from "@radix-ui/react-dropdown-menu";
import { Check, FunnelSimple, X } from "@phosphor-icons/react";
import { buttonClasses } from "@/components/ui/Button";
import { cx } from "@/lib/format";

export type GrupoFiltro = {
  /** Nombre del grupo en el menú, como «Mostrar» o «Plazo». */
  label: string;
  options: { value: string; label: string }[];
  value: string;
  onChange: (v: string) => void;
  /** La opción sin filtro: no se muestra como filtro activo. */
  porDefecto: string;
};

/**
 * Botón «Filtrar» (punto 6): para cuatro o más opciones que filtran una lista. Abre un menú con un grupo
 * de opciones por cada criterio (Radix DropdownMenu: flechas, Esc y foco de vuelta al botón).
 * Al lado se ve cada filtro activo, que se quita con su «×» y vuelve a la opción por defecto. Sin contadores.
 * Va al ras del borde derecho de la lista (los chips a su izquierda) y con el alto de los demás controles (44 px).
 * Las fechas entran como un grupo más con rangos listos («Últimos 7 días»), no como un campo suelto al lado.
 */
export function Filtrar({ grupos }: { grupos: GrupoFiltro[] }) {
  const activos = grupos.filter((g) => g.value !== g.porDefecto);
  return (
    <div className="ms-auto flex flex-wrap items-center justify-end gap-2">
      {/* Los chips van antes del botón también en el orden de foco: se leen de izquierda a derecha. */}
      {activos.map((g) => {
        const texto = g.options.find((o) => o.value === g.value)?.label ?? g.value;
        return (
          <button
            key={g.label}
            type="button"
            onClick={() => g.onChange(g.porDefecto)}
            aria-label={`Quitar el filtro ${texto}`}
            className="inline-flex h-control-md items-center gap-1 rounded-md border-2 border-primary bg-primary-tint pr-2 pl-3 type-label text-primary hover:border-primary-strong"
          >
            {texto}
            <X size={16} aria-hidden />
          </button>
        );
      })}
      <Menu.Root>
        <Menu.Trigger className={buttonClasses({ variant: "secondary", size: "md" })}>
          <FunnelSimple size={20} aria-hidden />
          Filtrar
        </Menu.Trigger>
        <Menu.Portal>
          <Menu.Content
            align="end"
            sideOffset={4}
            className="z-(--z-overlay) flex min-w-48 flex-col gap-1 rounded-md border-2 border-divider bg-surface p-2 shadow-floating"
          >
            {grupos.map((g, i) => (
              <div key={g.label} className={cx("flex flex-col", i > 0 && "mt-1 border-t-2 border-divider pt-2")}>
                <Menu.Label className="px-2 py-1 type-caption text-text-tertiary">{g.label}</Menu.Label>
                <Menu.RadioGroup value={g.value} onValueChange={g.onChange}>
                  {g.options.map((o) => (
                    <Menu.RadioItem
                      key={o.value}
                      value={o.value}
                      className="flex min-h-target cursor-pointer items-center gap-2 rounded-sm px-2 type-body-sm outline-none data-highlighted:bg-surface-hover data-[state=checked]:font-semibold data-[state=checked]:text-primary"
                    >
                      <span aria-hidden className="flex w-4 justify-center">
                        <Menu.ItemIndicator>
                          <Check size={16} />
                        </Menu.ItemIndicator>
                      </span>
                      {o.label}
                    </Menu.RadioItem>
                  ))}
                </Menu.RadioGroup>
              </div>
            ))}
          </Menu.Content>
        </Menu.Portal>
      </Menu.Root>
    </div>
  );
}
