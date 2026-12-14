"use client";

import { useId, useRef, type KeyboardEvent, type ReactNode } from "react";
import { cx } from "@/lib/format";

export type TabOption<T extends string> = { value: T; label: string };

/**
 * Pestañas (punto 6): para cambiar entre 2 o 3 vistas de la misma pantalla. Patrón ARIA `tablist`:
 * una sola parada de tab, flechas y Inicio/Fin. La activa lleva subrayado de 2 px en azul noche; sin bordes ni contadores.
 * El contenido de la vista va como hijo: queda dentro del `tabpanel` de la pestaña activa.
 * Para 4 o más opciones que filtran una lista, usa `Filtrar`; para un cambio de modo corto, `Segmented`.
 */
export function Tabs<T extends string>({
  label,
  options,
  value,
  onChange,
  children,
}: {
  label: string;
  options: TabOption<T>[];
  value: T;
  onChange: (v: T) => void;
  children: ReactNode;
}) {
  const id = useId();
  const refs = useRef<(HTMLButtonElement | null)[]>([]);
  const index = options.findIndex((o) => o.value === value);

  function onKeyDown(e: KeyboardEvent) {
    const step = e.key === "ArrowRight" ? 1 : e.key === "ArrowLeft" ? -1 : 0;
    const edge = e.key === "Home" ? 0 : e.key === "End" ? options.length - 1 : -1;
    if (!step && edge < 0) return;
    e.preventDefault();
    const next = edge >= 0 ? edge : (index + step + options.length) % options.length;
    onChange(options[next].value);
    refs.current[next]?.focus();
  }

  return (
    <div className="flex flex-col gap-6">
      <div role="tablist" aria-label={label} onKeyDown={onKeyDown} className="flex flex-wrap gap-x-6 border-b-2 border-divider">
        {options.map((o, i) => {
          const on = o.value === value;
          return (
            <button
              key={o.value}
              ref={(el) => {
                refs.current[i] = el;
              }}
              id={`${id}-${o.value}`}
              type="button"
              role="tab"
              aria-selected={on}
              aria-controls={`${id}-panel`}
              tabIndex={on ? 0 : -1}
              onClick={() => onChange(o.value)}
              className={cx(
                "-mb-0.5 min-h-target border-b-2 px-1 type-label whitespace-nowrap transition-colors duration-(--duration-fast) ease-standard",
                on ? "border-primary font-semibold text-primary" : "border-transparent text-text-secondary hover:border-border-control hover:text-text",
              )}
            >
              {o.label}
            </button>
          );
        })}
      </div>
      <div role="tabpanel" id={`${id}-panel`} aria-labelledby={`${id}-${value}`} className="flex flex-col gap-6">
        {children}
      </div>
    </div>
  );
}
