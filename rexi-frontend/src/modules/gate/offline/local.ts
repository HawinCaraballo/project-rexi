import { horaCorta } from "@/lib/fechas";
import type { GateEventKind, GateInside, GateMatch, GateSearch, GateUnit, OfflineEventKind, OfflineList, OfflineVisit } from "../types";
import type { RegistroLocal } from "./caseta";

/**
 * Búsqueda en la lista descargada (F9c). Da las mismas franjas que `GateSearch` del backend, con lo que se sabe sin conexión:
 * no revisa el cupo ni la mora. Lo que está en la cola ya cuenta para saber quién está adentro.
 */

const limpiar = (s: string) => s.replace(/[\s.-]/g, "").toUpperCase();
/** Guion que no parte la línea. */
const nb = (unidad: string) => unidad.replace("-", "‑");

const vacia: OfflineList = { downloadedAt: "", expiresAt: "", units: [], vehicles: [], visits: [] };

const etiqueta = (lista: OfflineList, unidad: string | undefined) => lista.units.find((u) => u.id === unidad)?.label ?? "";

/** Último movimiento en la cola: hora si entró, null si salió, undefined si no hay. */
function enCola(cola: RegistroLocal[], id: string): string | null | undefined {
  const r = cola.findLast((x) => x.refId === id && /Entry$|Exit$/.test(x.kind));
  return r && (r.kind.endsWith("Entry") ? r.at : null);
}

/** Las de la lista más las que se registraron por llamada y aún no suben. */
function visitas(lista: OfflineList, cola: RegistroLocal[]): OfflineVisit[] {
  const rapidas = cola
    .filter((r) => r.kind === "quick")
    .map((r) => ({
      id: r.localId,
      unitId: r.unitId!,
      name: r.name!,
      plate: r.plate ?? null,
      code: "",
      enteredAt: r.at,
      windows: [{ from: r.at, until: new Date(new Date(r.at).getTime() + (r.durationHours ?? 1) * 3_600_000).toISOString() }],
    }));
  return [...lista.visits, ...rapidas].map((v) => {
    const mov = enCola(cola, v.id);
    return mov === undefined ? v : { ...v, enteredAt: mov };
  });
}

const base = { canCall: false, claimsResident: false, emergency: false, note: null };

function deVehiculo(lista: OfflineList, cola: RegistroLocal[], v: OfflineList["vehicles"][number]): GateMatch {
  const unit = etiqueta(lista, v.unitId);
  const mov = enCola(cola, v.id);
  return {
    ...base,
    type: "vehicle",
    id: v.id,
    unitId: v.unitId,
    unit,
    name: v.plate,
    label: `${v.plate} | Vehículo de ${unit}`,
    outcome: "authorized",
    detail: `Vehículo residente | ${v.plate} | Unidad ${nb(unit)}`,
    inside: mov === undefined ? v.inside : mov !== null,
    canEnter: true,
  };
}

function deVisita(lista: OfflineList, v: OfflineVisit, ahora: number): GateMatch {
  const unit = etiqueta(lista, v.unitId);
  const m = { ...base, type: "visit" as const, id: v.id, unitId: v.unitId, unit, name: v.name, label: `${v.name} | Visita a ${unit}`, inside: Boolean(v.enteredAt) };
  const a = `${v.name} | Visita a ${nb(unit)}`;
  if (v.enteredAt) return { ...m, outcome: "authorized", detail: a, note: `Ya registró entrada a las ${horaCorta(v.enteredAt)}`, canEnter: true };
  const rato = v.windows.find((w) => new Date(w.from).getTime() <= ahora && ahora <= new Date(w.until).getTime());
  if (rato) return { ...m, outcome: "authorized", detail: `${a}${v.plate ? ` | ${v.plate}` : ""} | Hasta las ${horaCorta(rato.until)}`, canEnter: true };
  const sigue = v.windows.find((w) => new Date(w.from).getTime() > ahora);
  return { ...m, outcome: "denied", detail: a, note: sigue ? `Aún no vigente: empieza a las ${horaCorta(sigue.from)}` : "QR vencido", canEnter: false, canCall: true };
}

export function buscarLocal(texto: string, lista: OfflineList | null, cola: RegistroLocal[], ahora = Date.now()): GateSearch {
  const l = lista ?? vacia;
  const q = limpiar(texto);
  const r = { query: q, matches: [], unitId: null, suggestions: [] };
  const vs = visitas(l, cola);
  const porCodigo = vs.find((v) => v.code && v.code === q);
  if (porCodigo) return { ...r, kind: "match", matches: [deVisita(l, porCodigo, ahora)] };
  const unidad = l.units.find((u) => limpiar(u.label) === q);
  if (unidad) return { ...r, kind: "unit", unitId: unidad.id };
  const deVisitas = vs.filter((v) => v.plate === q).map((v) => deVisita(l, v, ahora));
  const matches = [...l.vehicles.filter((v) => v.plate === q).map((v) => deVehiculo(l, cola, v)), ...deVisitas];
  if (matches.length === 1) return { ...r, kind: "match", matches };
  // Visita y vehículo de la misma unidad con la misma placa: manda la visita.
  if (matches.length > 1 && deVisitas.length === 1 && matches.every((m) => m.unitId === deVisitas[0].unitId)) return { ...r, kind: "match", matches: deVisitas };
  if (matches.length > 1) return { ...r, kind: "many", matches };
  const placas = new Set([...l.vehicles.map((v) => v.plate), ...vs.flatMap((v) => v.plate ?? [])]);
  const suggestions = [...placas].filter((p) => p.length === q.length && [...p].filter((c, i) => c !== q[i]).length === 1).slice(0, 3);
  return { ...r, kind: "none", suggestions };
}

export function visitaLocal(id: string, lista: OfflineList | null, cola: RegistroLocal[]): GateMatch | null {
  const l = lista ?? vacia;
  const v = visitas(l, cola).find((x) => x.id === id);
  return v ? deVisita(l, v, Date.now()) : null;
}

/** Para «Llamar a la unidad»: sin teléfonos, que no se guardan. */
export function unidadLocal(id: string, lista: OfflineList | null, cola: RegistroLocal[]): GateUnit {
  const l = lista ?? vacia;
  const ahora = Date.now();
  return {
    id,
    label: etiqueta(l, id),
    residents: [],
    visitorsBlocked: false,
    expected: visitas(l, cola)
      .filter((v) => v.unitId === id && !v.enteredAt && v.windows.some((w) => new Date(w.until).getTime() > ahora))
      .map((v) => ({ id: v.id, name: v.name, window: `Desde las ${horaCorta(v.windows[0].from)}` })),
  };
}

/** B2 sin conexión: quién está adentro. `salida`: la suya espera en la cola. */
export function adentroLocal(lista: OfflineList | null, cola: RegistroLocal[]): (GateInside & { salida: boolean })[] {
  const l = lista ?? vacia;
  const ahora = Date.now();
  return visitas(l, cola).flatMap((v) => {
    const entro = v.enteredAt ?? cola.findLast((r) => (r.kind === "visitEntry" && r.refId === v.id) || r.localId === v.id)?.at ?? l.visits.find((x) => x.id === v.id)?.enteredAt;
    if (!entro) return [];
    const until = v.windows.at(-1)?.until ?? null;
    return [{ id: v.id, name: v.name, unit: etiqueta(l, v.unitId), plate: v.plate, enteredAt: entro, until, expired: Boolean(until) && new Date(until!).getTime() < ahora, usesParking: false, salida: !v.enteredAt }];
  });
}

const tipoDe: Record<OfflineEventKind, GateEventKind> = {
  vehicleEntry: "resident",
  vehicleExit: "exit",
  visitEntry: "entry",
  visitExit: "exit",
  quick: "entry",
  resident: "resident",
  denied: "denied",
  emergency: "emergency",
};

/** La cola como filas de la bitácora, lo más reciente primero. */
export const bitacoraLocal = (lista: OfflineList | null, cola: RegistroLocal[]) =>
  cola
    .map((r) => ({ id: r.localId, kind: tipoDe[r.kind], who: (r.kind.startsWith("vehicle") ? r.plate : r.name) ?? "Visitante sin registro", unit: etiqueta(lista ?? vacia, r.unitId), note: r.note ?? null, at: r.at, voided: false }))
    .reverse();
