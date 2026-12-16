"use client";

import { useEffect, useState } from "react";
import { AHORA } from "@/data";
import { USE_DEMO_DATA } from "@/lib/constants";
import { hoy } from "@/lib/fechas";

/**
 * «Hoy» para usar al renderizar un componente de cliente. Leer la hora al renderizar rompe el prerender
 * (Next lo rechaza en la compilación de producción), así que parte del día fijo de los datos de ejemplo
 * y, ya montado, pasa al día real. El HTML inicial es igual en servidor y en cliente: no hay desajuste al hidratar.
 */
export function useHoy(): string {
  const [dia, setDia] = useState(() => AHORA.slice(0, 10));
  useEffect(() => {
    // Con datos de la demo el día es fijo; con la API se lee tras montar y se refresca al volver a la pestaña.
    if (USE_DEMO_DATA) return;
    const leer = () => setDia(hoy());
    leer();
    document.addEventListener("visibilitychange", leer);
    return () => document.removeEventListener("visibilitychange", leer);
  }, []);
  return dia;
}
