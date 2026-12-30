"use client";

import { create } from "zustand";
import type { OfflineEvent, OfflineList } from "../types";

const LISTA = "rexi-caseta-lista";
const COLA = "rexi-caseta-cola";

type ListaGuardada = OfflineList & { complexId: string };
/** `complexId`: solo lo sube una sesión del mismo conjunto. `dudoso`: se intentó en línea y no se supo si llegó; no se puede deshacer aquí. */
export type RegistroLocal = OfflineEvent & { complexId: string; dudoso?: boolean };

/**
 * Lo que guarda el equipo de la caseta (CU-1.09.11). *Supuesto, por aprobar con ingeniería*: va en el almacenamiento del navegador, sin cifrar;
 * por eso la lista lleva lo mínimo, vence a las 12 horas y se borra al cerrar la sesión. La cola no se borra hasta que sube.
 */
interface Caseta {
  lista: ListaGuardada | null;
  cola: RegistroLocal[];
  /** La caseta trabaja con lo guardado: no hay internet, el servidor no responde o aún falta subir la cola. */
  sinConexion: boolean;
  /** Lo que subió al volver, para avisarlo. */
  sincronizado: { total: number; revision: number } | null;
  /** Hay conexión, pero la API no recibió la cola. */
  atascado: boolean;
  /** El navegador no deja guardar: lo registrado vive solo mientras la página siga abierta. */
  soloMemoria: boolean;
  guardarLista: (lista: OfflineList, complexId: string) => void;
  borrarLista: () => void;
  encolar: (r: RegistroLocal) => void;
  /** Quita lo que ya subió o se deshizo. */
  quitar: (localIds: string[]) => void;
  /** Lee de nuevo lo guardado (otra pestaña lo cambió). */
  releer: () => void;
}

function leer<T>(clave: string): T | null {
  try {
    return JSON.parse(localStorage.getItem(clave) ?? "null") as T | null;
  } catch {
    return null;
  }
}

/** Con null, borra. Devuelve si quedó guardado. */
function escribir(clave: string, valor: unknown): boolean {
  try {
    if (valor === null) localStorage.removeItem(clave);
    else localStorage.setItem(clave, JSON.stringify(valor));
    return true;
  } catch {
    return false;
  }
}

/** Vencida, solo quedan las unidades: sin nombres ni placas, y se puede seguir registrando. */
function vigente(lista: ListaGuardada | null): ListaGuardada | null {
  if (!lista || new Date(lista.expiresAt).getTime() > Date.now()) return lista;
  return { ...lista, vehicles: [], visits: [] };
}

export const listaVencida = (lista: OfflineList | null) => !lista || new Date(lista.expiresAt).getTime() <= Date.now();

export const useCaseta = create<Caseta>((set, get) => {
  /** Otra pestaña pudo agregar: se parte de lo guardado, salvo que el navegador no deje guardar. */
  const colaActual = () => (get().soloMemoria ? get().cola : (leer<RegistroLocal[]>(COLA) ?? []));
  const guardarCola = (cola: RegistroLocal[]) => set({ cola, soloMemoria: !escribir(COLA, cola.length ? cola : null) });
  return {
    lista: null,
    cola: [],
    sinConexion: false,
    sincronizado: null,
    atascado: false,
    soloMemoria: false,
    guardarLista: (lista, complexId) => {
      const guardada = { ...lista, complexId };
      escribir(LISTA, guardada);
      set({ lista: guardada });
    },
    borrarLista: () => {
      escribir(LISTA, null);
      set({ lista: null });
    },
    encolar: (r) => guardarCola([...colaActual(), r]),
    quitar: (ids) => guardarCola(colaActual().filter((r) => !ids.includes(r.localId))),
    releer: () => {
      const guardada = leer<ListaGuardada>(LISTA);
      const lista = vigente(guardada);
      if (lista !== guardada) escribir(LISTA, lista);
      set({ lista, ...(get().soloMemoria ? {} : { cola: leer<RegistroLocal[]>(COLA) ?? [] }) });
    },
  };
});

if (typeof window !== "undefined") {
  useCaseta.getState().releer();
  window.addEventListener("storage", (e) => {
    if (e.key === LISTA || e.key === COLA || e.key === null) useCaseta.getState().releer();
  });
}
