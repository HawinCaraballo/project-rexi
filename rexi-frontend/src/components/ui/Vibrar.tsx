"use client";

import { useEffect } from "react";

/**
 * K1 (motion-spec): vibración corta al mostrar el resultado de portería, solo en celulares que la soportan.
 * Una para autorizado o a pie, dos para no autorizado. No hace nada con «reducir movimiento».
 */
export function Vibrar({ patron }: { patron: number[] }) {
  useEffect(() => {
    if (typeof navigator === "undefined" || !("vibrate" in navigator)) return;
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    // El navegador solo deja vibrar después de un toque; al cargar una página con el resultado ya puesto, no se intenta.
    if (!navigator.userActivation?.hasBeenActive) return;
    navigator.vibrate(patron);
  }, [patron]);
  return null;
}
