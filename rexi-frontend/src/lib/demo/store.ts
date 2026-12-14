"use client";

/**
 * Almacén de la demo: un «backend falso» que vive en el navegador.
 *
 * - Las tres superficies (administradora, residente y portería) leen y escriben aquí, así que lo que
 *   hace un perfil lo ve el otro: el residente registra un carro, la administradora lo aprueba y
 *   portería lo encuentra por la placa.
 * - Se guarda en `localStorage`: sobrevive a recargar la página y se sincroniza entre pestañas
 *   abiertas en el mismo navegador (una con el residente y otra con portería, por ejemplo).
 * - `reiniciarDemo()` vuelve a los datos de ejemplo. Úsalo antes de cada presentación.
 * - No hay servidor: cada navegador tiene su propia copia.
 *
 * Para ingeniería: cada acción de este archivo es un endpoint del backend real. La semilla sale de
 * los mismos datos de ejemplo de `@/data` y de los `datos.ts` de cada módulo.
 *
 * Uso en una pantalla (componente de cliente):
 *   const { vehiculos } = useDemo();
 *   actualizarDemo((d) => ({ ...d, vehiculos: d.vehiculos.map(...) }));
 *
 * Los escenarios de la barra de estados (vacío, error, cargando…) siguen mandando sobre estos datos:
 * el almacén solo reemplaza los datos del estado normal.
 */

import { useSyncExternalStore } from "react";
import { pagos, visitas, type Pago, type Visita } from "@/data";
import { vehiculosAdmin, type VehiculoAdmin } from "@/app/[locale]/administradora/vehiculos/datos";
import { encomiendasIniciales, type Encomienda } from "@/app/[locale]/porteria/encomiendas/datos";
import { bitacora, type Evento } from "@/app/[locale]/porteria/bitacora/datos";

export type EstadoDemo = {
  vehiculos: VehiculoAdmin[];
  visitas: Visita[];
  pagos: Pago[];
  encomiendas: Encomienda[];
  /** Bitácora de portería, de la más reciente a la más antigua. */
  eventos: Evento[];
};

/** Sube la versión si cambia la forma de los datos: las copias viejas se descartan solas. */
const CLAVE = "rexi-demo-v2";

const semilla = (): EstadoDemo => ({
  vehiculos: vehiculosAdmin,
  visitas,
  pagos,
  encomiendas: encomiendasIniciales,
  eventos: bitacora,
});

const SEMILLA = semilla();
let actual: EstadoDemo = SEMILLA;
let leido = false;
const oyentes = new Set<() => void>();

function leer(): EstadoDemo {
  if (leido || typeof window === "undefined") return actual;
  leido = true;
  try {
    const guardado = window.localStorage.getItem(CLAVE);
    if (guardado) actual = { ...SEMILLA, ...(JSON.parse(guardado) as Partial<EstadoDemo>) };
  } catch {
    actual = SEMILLA;
  }
  return actual;
}

function avisar() {
  oyentes.forEach((o) => o());
}

function suscribir(oyente: () => void) {
  oyentes.add(oyente);
  // Otra pestaña cambió los datos: se relee.
  const alCambiar = (e: StorageEvent) => {
    if (e.key !== CLAVE) return;
    leido = false;
    actual = SEMILLA;
    leer();
    avisar();
  };
  window.addEventListener("storage", alCambiar);
  return () => {
    oyentes.delete(oyente);
    window.removeEventListener("storage", alCambiar);
  };
}

/** Todos los datos de la demo. El objeto solo cambia cuando cambian los datos. */
export function useDemo(): EstadoDemo {
  return useSyncExternalStore(suscribir, leer, () => SEMILLA);
}

/** Cambia los datos de la demo y los guarda. La función recibe el estado y devuelve el nuevo. */
export function actualizarDemo(cambio: (d: EstadoDemo) => EstadoDemo) {
  actual = cambio(leer());
  try {
    window.localStorage.setItem(CLAVE, JSON.stringify(actual));
  } catch {
    // Sin almacenamiento (modo privado lleno): la demo sigue en memoria.
  }
  avisar();
}

/** Vuelve a los datos de ejemplo. */
export function reiniciarDemo() {
  actual = SEMILLA;
  try {
    window.localStorage.removeItem(CLAVE);
  } catch {}
  avisar();
}

/** Lectura fuera de React (por ejemplo, dentro de un manejador). */
export const datosDemo = () => leer();

/** Id nuevo para registros creados en la demo. */
export const idDemo = (prefijo: string) => `${prefijo}-demo-${Date.now().toString(36)}`;
