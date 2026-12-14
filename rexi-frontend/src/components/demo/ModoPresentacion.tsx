"use client";

import { useSyncExternalStore } from "react";
import { Switch } from "@/components/ui/Choice";

/**
 * Modo presentación: oculta las barras punteadas de estados y el índice de pantallas (todo lo que lleva
 * `data-wireframe`). Viene encendido; se apaga para revisar estados y se recuerda en este navegador.
 * El script de `app/layout.tsx` lo aplica antes de pintar, así no parpadean las barras.
 */
const CLAVE = "rexi-presentacion";
const oyentes = new Set<() => void>();

const leer = () => document.documentElement.hasAttribute("data-presentacion");

function cambiar(encendido: boolean) {
  if (encendido) document.documentElement.dataset.presentacion = "";
  else delete document.documentElement.dataset.presentacion;
  try {
    localStorage.setItem(CLAVE, encendido ? "1" : "0");
  } catch {}
  oyentes.forEach((o) => o());
}

function suscribir(o: () => void) {
  oyentes.add(o);
  return () => {
    oyentes.delete(o);
  };
}

export function ModoPresentacion() {
  const encendido = useSyncExternalStore(suscribir, leer, () => true);
  return (
    <div className="w-full max-w-reading">
      <Switch
        label="Modo presentación"
        help="Oculta las barras de estados del prototipo y la lista de pantallas."
        checked={encendido}
        onChange={cambiar}
      />
    </div>
  );
}
