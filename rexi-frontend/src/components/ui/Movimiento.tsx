"use client";

import { useCallback, useRef, useState } from "react";
import { cx } from "@/lib/format";

/**
 * Piezas de movimiento de `motion/motion-spec.md`. Duraciones y curvas solo de los tokens.
 * Con «reducir movimiento», globals.css las deja en cambios de opacidad.
 */

/** K3: chulo que se dibuja en 300 ms (comprobante enviado, cuenta activada, contraseña guardada). */
export function Chulo({ size = 40, className }: { size?: number; className?: string }) {
  return (
    <svg width={size} height={size} viewBox="0 0 40 40" aria-hidden className={cx("motion-check shrink-0", className)}>
      <circle cx="20" cy="20" r="18" fill="currentColor" opacity="0.12" />
      <path
        d="M12 20.5 17.5 26 28 14"
        fill="none"
        stroke="currentColor"
        strokeWidth="2.5"
        strokeLinecap="round"
        strokeLinejoin="round"
        pathLength={1}
        strokeDasharray={1}
        className="animate-[check-draw_var(--duration-slow)_var(--ease-enter)_both]"
      />
    </svg>
  );
}

/** K4: la cifra nueva entra con 4 px de desplazamiento cuando cambia el valor. */
export function CifraQueCambia({ valor, className }: { valor: string; className?: string }) {
  return (
    <span key={valor} className={cx("inline-block animate-[value-in_var(--duration-base)_var(--ease-enter)]", className)}>
      {valor}
    </span>
  );
}

/** Duración de la salida de una fila (`--duration-base`). */
export const DURACION_SALIDA = 200;

/**
 * K5: fila que sale de la lista. `sacar(id, luego)` marca la fila, espera la animación y ejecuta `luego`
 * (quitarla del estado). La tabla aplica la salida con `saliendo`.
 */
export function useSalida() {
  const [saliendo, setSaliendo] = useState<Set<string>>(new Set());
  const timers = useRef<number[]>([]);
  const sacar = useCallback((id: string, luego: () => void) => {
    setSaliendo((s) => new Set(s).add(id));
    const reducido = typeof window !== "undefined" && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    timers.current.push(
      window.setTimeout(() => {
        luego();
        setSaliendo((s) => {
          const n = new Set(s);
          n.delete(id);
          return n;
        });
      }, reducido ? 120 : DURACION_SALIDA),
    );
  }, []);
  /** Deshacer durante la salida: cancela lo pendiente para que el cambio no se aplique después. */
  const cancelar = useCallback(() => {
    timers.current.forEach((t) => window.clearTimeout(t));
    timers.current = [];
    setSaliendo(new Set());
  }, []);
  return { saliendo, sacar, cancelar };
}
