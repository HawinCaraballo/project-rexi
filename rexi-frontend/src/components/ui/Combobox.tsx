"use client";

import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent } from "react";
import { CaretDown, Check } from "@phosphor-icons/react";
import { cx } from "@/lib/format";
import { controlClass, FieldNote } from "./Field";

export type ComboOption = { value: string; label: string; hint?: string };

/**
 * Selector con buscador: para toda lista que sale de los datos y puede crecer (torres, zonas, unidades,
 * residentes). Las listas fijas y cortas (horas, duraciones, categorías) siguen en `Select`.
 * Patrón ARIA combobox: se escribe para filtrar, flechas para recorrer, Enter elige, Esc cierra.
 * La lista se abre debajo del campo y no tapa la etiqueta. Dentro de un diálogo va en el flujo, como el desplegable
 * de `FechaField`: si flotara, la cortaría el scroll del cuerpo del diálogo.
 */
export function Combobox({
  label,
  options,
  value,
  onChange,
  placeholder = "Escribe para buscar",
  help,
  error,
  required,
  className,
  name,
  disabled,
}: {
  label: string;
  options: ComboOption[];
  value: string | null;
  onChange: (v: string) => void;
  placeholder?: string;
  help?: string;
  error?: string;
  required?: boolean;
  className?: string;
  /** Para formularios: manda el valor elegido en un campo oculto con este nombre. */
  name?: string;
  disabled?: boolean;
}) {
  const id = useId();
  const selected = options.find((o) => o.value === value);
  const [query, setQuery] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const [fuera, setFuera] = useState(false);
  const caja = useRef<HTMLDivElement>(null);
  const [enFlujo, setEnFlujo] = useState(false);


  function abrir() {
    setEnFlujo(Boolean(caja.current?.closest('[role="dialog"]')));
    setOpen(true);
  }

  const shown = useMemo(() => {
    const q = (query ?? "").trim().toLowerCase();
    if (!q) return options;
    return options.filter((o) => `${o.label} ${o.hint ?? ""}`.toLowerCase().includes(q));
  }, [options, query]);

  const lista = useRef<HTMLUListElement>(null);
  const hayOpciones = shown.length > 0;
  // En el flujo de un diálogo, al abrir la lista queda a la vista dentro de su scroll.
  useEffect(() => {
    if (open && enFlujo && hayOpciones) lista.current?.scrollIntoView({ block: "nearest" });
  }, [open, enFlujo, hayOpciones]);

  function choose(o: ComboOption) {
    onChange(o.value);
    setQuery(null);
    setFuera(false);
    setOpen(false);
  }

  function onKeyDown(e: KeyboardEvent<HTMLInputElement>) {
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      e.preventDefault();
      if (!open) return abrir();
      const n = shown.length;
      if (n) setActive((a) => (a + (e.key === "ArrowDown" ? 1 : -1) + n) % n);
    } else if (e.key === "Enter" && open && shown[active]) {
      e.preventDefault();
      choose(shown[active]);
    } else if (e.key === "Escape") {
      setOpen(false);
      setQuery(null);
    }
  }

  const shownError = error ?? (fuera ? "Elige una opción de la lista" : undefined);
  const note = shownError ?? help;
  return (
    <div className={cx("flex flex-col gap-2", className)}>
      <label htmlFor={id} className="type-label text-text">
        {label}
        {required && <span aria-hidden className="text-danger"> *</span>}
      </label>
      <div ref={caja} className="relative">
        {/* El campo y su flecha van juntos: la flecha se centra en el campo aunque la lista vaya en el flujo. */}
        <div className="relative">
          <input
            id={id}
            role="combobox"
            aria-expanded={open}
            aria-controls={`${id}-list`}
            aria-autocomplete="list"
            aria-activedescendant={open && shown[active] ? `${id}-${shown[active].value}` : undefined}
            aria-invalid={shownError ? true : undefined}
            aria-describedby={note ? `${id}-note` : undefined}
            autoComplete="off"
            disabled={disabled}
            placeholder={placeholder}
            value={query ?? selected?.label ?? ""}
            onChange={(e) => {
              setQuery(e.target.value);
              setFuera(false);
              setActive(0);
              abrir();
            }}
            onFocus={(e) => e.target.select()}
            onClick={abrir}
            onBlur={() => {
              setOpen(false);
              const q = (query ?? "").trim().toLowerCase();
              if (query === null) return;
              const exacta = options.find((o) => o.label.toLowerCase() === q || o.value.toLowerCase() === q);
              if (exacta) return choose(exacta);
              if (!q) return setQuery(null);
              if (shown.length === 1) return choose(shown[0]);
              setFuera(true);
            }}
            onKeyDown={onKeyDown}
            className={cx(controlClass(shownError), "h-control-md pr-10")}
          />
          {name && <input type="hidden" name={name} value={value ?? ""} />}
          <CaretDown size={20} aria-hidden className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-text-secondary" />
        </div>
        <p aria-live="polite" className="sr-only">
          {open && shown.length === 0 ? "Sin resultados" : ""}
        </p>
        {open && shown.length === 0 && (
          <p className={cx("mt-2 rounded-md bg-surface px-3 py-2 type-body-sm text-text-secondary shadow-floating", !enFlujo && "absolute inset-x-0 top-full z-(--z-overlay)")}>Sin resultados</p>
        )}
        {open && shown.length > 0 && (
          <ul
            id={`${id}-list`}
            role="listbox"
            aria-label={label}
            ref={lista}
            className={cx("mt-2 max-h-72 overflow-y-auto rounded-md bg-surface py-2 shadow-floating", !enFlujo && "absolute inset-x-0 top-full z-(--z-overlay)")}
          >
            {shown.map((o, i) => (
              <li
                key={o.value}
                id={`${id}-${o.value}`}
                role="option"
                aria-selected={o.value === value}
                onMouseDown={(e) => e.preventDefault()}
                onClick={() => choose(o)}
                onMouseMove={() => setActive(i)}
                className={cx("flex min-h-target cursor-pointer items-center gap-3 px-3 type-body", i === active && "bg-surface-subtle")}
              >
                <span className="flex-1">
                  {o.label}
                  {o.hint && <span className="ml-2 type-body-sm text-text-tertiary">{o.hint}</span>}
                </span>
                {o.value === value && <Check size={20} aria-hidden className="text-primary" />}
              </li>
            ))}
          </ul>
        )}
      </div>
      <FieldNote id={`${id}-note`} error={shownError} help={help} />
    </div>
  );
}
