"use client";

import { useAuthStore } from "@/store/authStore";
import type { ApiError } from "@/types/api";
import { offlineService } from "../services/offlineService";
import { useCaseta } from "./caseta";

/** Un poco más que el aviso con «Deshacer» (10 s): lo que aún se puede deshacer no sube. */
const ESPERA = 11_000;
const LOTE = 100;

const espera = (ms: number) => new Promise((r) => setTimeout(r, ms));

/** Solo portería guarda en el equipo: la administradora puede abrir estas pantallas desde el suyo. */
export const vigilante = () => {
  const u = useAuthStore.getState().user;
  return u?.role === "Guard" ? u : null;
};

/** No llegó al servidor o el servidor no respondió. Con cualquier otro error, la API sí contestó. */
export const esCaida = (e: unknown) => [0, 408, 502, 503, 504].includes((e as ApiError).status);

export function marcarSinConexion() {
  if (vigilante()) useCaseta.setState({ sinConexion: true, sincronizado: null });
}

async function descargar() {
  const lista = await offlineService.list();
  const u = vigilante();
  if (u) useCaseta.getState().guardarLista(lista, u.complexId);
}

let pendiente: ReturnType<typeof setTimeout> | undefined;

/** Tras registrar o si algo cambió en portería. Varias seguidas piden una sola. */
export function refrescarLista() {
  if (!vigilante() || useCaseta.getState().sinConexion) return;
  clearTimeout(pendiente);
  pendiente = setTimeout(() => void descargar().catch(() => undefined), 2_000);
}

const mias = () => useCaseta.getState().cola.filter((r) => r.complexId === vigilante()?.complexId);

let subiendo: Promise<void> | null = null;

/** Sube la cola en el orden en que pasó. Rechaza si algo no subió. `yaMismo`: también lo que aún se puede deshacer. */
export function subirCola(yaMismo = false): Promise<void> {
  subiendo ??= (async () => {
    for (let cola = mias(); cola.length > 0; cola = mias()) {
      const listos = yaMismo ? cola : cola.filter((r) => Date.now() - new Date(r.at).getTime() >= ESPERA);
      if (listos.length === 0) {
        await espera(1_000);
        continue;
      }
      const lote = listos.slice(0, LOTE);
      const { localIds, review } = await offlineService.sync(
        lote.map(({ localId, kind, at, guardId, refId, unitId, name, plate, durationHours, note }) => ({ localId, kind, at, guardId, refId, unitId, name, plate, durationHours, note })),
      );
      useCaseta.getState().quitar(localIds);
      useCaseta.setState((s) => ({ sincronizado: { total: (s.sincronizado?.total ?? 0) + localIds.length, revision: (s.sincronizado?.revision ?? 0) + review } }));
    }
  })().finally(() => (subiendo = null));
  return subiendo;
}

let revisando: Promise<boolean> | null = null;

/**
 * Prueba si volvió la conexión. Si volvió, sube la cola y solo entonces la caseta deja la lista guardada:
 * así nadie registra dos veces a quien aún está en la cola. Devuelve si quedó en línea.
 */
export function reconectar(): Promise<boolean> {
  revisando ??= (async () => {
    try {
      await descargar();
    } catch {
      return false;
    }
    const habia = mias().length > 0;
    try {
      await subirCola();
      // Con lo que acaba de subir, la lista ya dice quién está adentro.
      if (habia) await descargar();
      useCaseta.setState({ sinConexion: false, atascado: false });
      return true;
    } catch (e) {
      if (esCaida(e)) return false;
      // La API contestó, pero no recibió la cola: se atiende en línea y se vuelve a intentar.
      useCaseta.setState({ sinConexion: false, atascado: true });
      return true;
    }
  })().finally(() => (revisando = null));
  return revisando;
}
