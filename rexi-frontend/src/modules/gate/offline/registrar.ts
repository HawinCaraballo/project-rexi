import type { GateEvent, OfflineEvent } from "../types";
import { useCaseta } from "./caseta";
import { esCaida, marcarSinConexion, vigilante } from "./sincronizar";

type Registro = Omit<OfflineEvent, "localId" | "at" | "guardId">;

export type Registrado = { local: true; localId: string; deshacer: boolean } | { local: false; evento: GateEvent };

/**
 * Registra en línea y, si no hay conexión, en el equipo (CU-1.09.11). El mismo id viaja en los dos casos: si el servidor
 * alcanzó a guardarlo y la respuesta se perdió, al subir la cola no se duplica.
 */
export async function registrar(r: Registro, enLinea: (localId: string) => Promise<GateEvent>): Promise<Registrado> {
  const localId = crypto.randomUUID();
  const at = new Date().toISOString();
  const { sinConexion, cola, encolar } = useCaseta.getState();
  // Si la entrada de esta visita aún está en la cola, su salida también va a la cola.
  const enEquipo = sinConexion || cola.some((x) => x.localId === r.refId);
  if (!enEquipo) {
    try {
      return { local: false, evento: await enLinea(localId) };
    } catch (e) {
      if (!esCaida(e) || !vigilante()) throw e;
    }
  }
  const u = vigilante()!;
  encolar({ ...r, localId, at, guardId: u.id, complexId: u.complexId, ...(enEquipo ? {} : { dudoso: true }) });
  if (!sinConexion) marcarSinConexion();
  return { local: true, localId, deshacer: enEquipo };
}
