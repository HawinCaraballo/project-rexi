"use client";

import { useEffect, useId, useLayoutEffect, useRef, useState, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { cx } from "@/lib/format";

/**
 * Átomos/Tooltip. Explicación corta que se abre al pasar el mouse, al enfocar o al tocar; Esc o tocar fuera la cierra.
 * El disparador es un botón con área táctil de 44 px (`triggerClassName` ajusta forma y área).
 * Fondo de texto, letra blanca body-sm, ancho 256 con tope en celular, sombra flotante.
 * Abierto se dibuja encima de todo (portal, posición fija): una tabla o una caja con scroll no lo corta.
 * Va debajo del disparador; si no cabe, arriba. Nunca se sale por los lados de la pantalla.
 */
export function Tooltip({
  trigger,
  children,
  label,
  align = "start",
  triggerClassName,
}: {
  trigger: ReactNode;
  children: ReactNode;
  /** Nombre accesible del disparador cuando es solo un ícono. */
  label?: string;
  align?: "start" | "end";
  triggerClassName?: string;
}) {
  const [open, setOpen] = useState(false);
  const id = useId();
  const box = useRef<HTMLSpanElement>(null);
  const tip = useRef<HTMLSpanElement>(null);
  // Se ubica escribiendo directo en el estilo del tooltip (sin estado): medir y mover antes de pintar.
  useLayoutEffect(() => {
    const el = tip.current;
    const t = box.current?.getBoundingClientRect();
    if (!open || !el || !t) return;
    const ancho = Math.min(256, window.innerWidth - 32);
    const alto = el.offsetHeight;
    const abajo = t.bottom + 8;
    const top = abajo + alto > window.innerHeight - 8 && t.top - 8 - alto > 8 ? t.top - 8 - alto : abajo;
    const deseado = align === "end" ? t.right - ancho : t.left;
    el.style.top = `${top}px`;
    el.style.left = `${Math.max(16, Math.min(deseado, window.innerWidth - 16 - ancho))}px`;
    el.style.visibility = "visible";
  }, [open, align]);

  useEffect(() => {
    if (!open) return;
    const close = (e: PointerEvent) => {
      if (!box.current?.contains(e.target as Node)) setOpen(false);
    };
    const esc = (e: KeyboardEvent) => e.key === "Escape" && setOpen(false);
    // Al desplazar la página o la tabla, el tooltip se cierra en vez de quedar flotando lejos de su botón.
    const mover = () => setOpen(false);
    document.addEventListener("pointerdown", close);
    document.addEventListener("keydown", esc);
    window.addEventListener("scroll", mover, true);
    window.addEventListener("resize", mover);
    return () => {
      document.removeEventListener("pointerdown", close);
      document.removeEventListener("keydown", esc);
      window.removeEventListener("scroll", mover, true);
      window.removeEventListener("resize", mover);
    };
  }, [open]);

  return (
    <span ref={box} className="relative inline-flex shrink-0" onMouseEnter={() => setOpen(true)} onMouseLeave={() => setOpen(false)}>
      <button
        type="button"
        aria-label={label}
        aria-describedby={id}
        aria-expanded={open}
        onClick={() => setOpen((o) => !o)}
        onFocus={() => setOpen(true)}
        onBlur={() => setOpen(false)}
        className={cx("relative inline-flex items-center rounded-sm before:absolute before:content-['']", triggerClassName)}
      >
        {trigger}
      </button>
      {open ? (
        createPortal(
          <span
            ref={tip}
            id={id}
            role="tooltip"
            style={{ top: 0, left: 0, visibility: "hidden" }}
            className="fixed z-(--z-dialog) w-64 max-w-[calc(100vw-32px)] rounded-md bg-text px-3 py-2 text-left type-body-sm font-normal whitespace-normal text-white shadow-floating"
          >
            {children}
          </span>,
          document.body,
        )
      ) : (
        <span id={id} role="tooltip" className="sr-only">
          {children}
        </span>
      )}
    </span>
  );
}
