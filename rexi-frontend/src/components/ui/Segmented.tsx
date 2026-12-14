"use client";

import { useRef, type KeyboardEvent } from "react";
import { cx } from "@/lib/format";

export type SegmentedOption<T extends string> = { value: T; label: string };

/**
 * Selector segmentado: filtros y pestañas cortas. Patrón ARIA de grupo de opciones:
 * una sola parada de tab y las flechas cambian la opción. Seleccionado con tinte y borde azul noche
 * (no compite con el botón principal), no seleccionado con borde gris. Solo etiqueta, sin contadores.
 * En celular ocupa todo el ancho y reparte las opciones en partes iguales; si no caben (letra grande), bajan de línea.
 */
export function Segmented<T extends string>({
  label,
  options,
  value,
  onChange,
}: {
  label: string;
  options: SegmentedOption<T>[];
  value: T;
  onChange: (v: T) => void;
}) {
  const refs = useRef<(HTMLButtonElement | null)[]>([]);
  const index = options.findIndex((o) => o.value === value);

  function onKeyDown(e: KeyboardEvent) {
    const step = e.key === "ArrowRight" || e.key === "ArrowDown" ? 1 : e.key === "ArrowLeft" || e.key === "ArrowUp" ? -1 : 0;
    const edge = e.key === "Home" ? 0 : e.key === "End" ? options.length - 1 : -1;
    if (!step && edge < 0) return;
    e.preventDefault();
    const next = edge >= 0 ? edge : (index + step + options.length) % options.length;
    onChange(options[next].value);
    refs.current[next]?.focus();
  }

  return (
    <div role="radiogroup" aria-label={label} onKeyDown={onKeyDown} className="-my-1 flex w-full flex-wrap gap-2 py-1 tablet:w-auto">
      {options.map((o, i) => {
        const on = o.value === value;
        return (
          <button
            key={o.value}
            ref={(el) => {
              refs.current[i] = el;
            }}
            type="button"
            role="radio"
            aria-checked={on}
            tabIndex={on ? 0 : -1}
            onClick={() => onChange(o.value)}
            className={cx(
              "relative h-control-sm flex-auto rounded-md px-2 type-label whitespace-nowrap tablet:flex-none tablet:px-3",
              "before:absolute before:inset-x-0 before:-inset-y-1 before:content-['']",
              "transition-colors duration-(--duration-fast) ease-standard",
              on ? "border-2 border-primary bg-primary-tint font-semibold text-primary" : "border-2 border-border-control bg-surface text-primary hover:bg-surface-hover active:bg-primary-tint",
            )}
          >
            {o.label}
          </button>
        );
      })}
    </div>
  );
}
