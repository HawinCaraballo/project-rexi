/**
 * F7a · Encomiendas (B3). Todo es inventado: remitentes, horas y códigos.
 * La mora no afecta las encomiendas. El código de retiro es uno por unidad y sirve para todas sus pendientes.
 */
export type TipoEncomienda = "paquete" | "sobre" | "documento";

export type Encomienda = {
  id: string;
  /** null = se registró «sin unidad» y queda en la bandeja para resolver. */
  unidadId: string | null;
  tipo: TipoEncomienda;
  remitente?: string;
  /** A quién va dirigida, cuando no se sabe la unidad. */
  destinatario?: string;
  llego: string;
  entregada?: { a: string; hora: string; como: "codigo" | "documento" };
  /** Ya se le envió el recordatorio de los 3 días. */
  recordatorio?: boolean;
};

export const textoTipo: Record<TipoEncomienda, string> = { paquete: "Paquete", sobre: "Sobre", documento: "Documento" };

/** Código de retiro por unidad (4 dígitos, inventado). */
export const codigos: Record<string, string> = { "A-103": "4821", "B-101": "7360", "A-404": "1597", "B-302": "2684" };

export function codigoDe(unidadId: string): string {
  if (codigos[unidadId]) return codigos[unidadId];
  const n = [...unidadId].reduce((s, c) => s * 31 + c.charCodeAt(0), 7) % 9000;
  return String(1000 + n);
}

export const encomiendasIniciales: Encomienda[] = [
  { id: "enc-1", unidadId: "A-103", tipo: "paquete", remitente: "Tienda Ejemplo", llego: "2026-12-11T08:20:00-05:00" },
  { id: "enc-2", unidadId: "A-103", tipo: "sobre", remitente: "Banco Ficticio", llego: "2026-12-10T16:05:00-05:00" },
  { id: "enc-3", unidadId: "B-101", tipo: "paquete", remitente: "Mensajería Ejemplo", llego: "2026-12-11T09:40:00-05:00" },
  { id: "enc-4", unidadId: "A-404", tipo: "documento", remitente: "Notaría de Ejemplo", llego: "2026-12-07T11:30:00-05:00", recordatorio: true },
  { id: "enc-5", unidadId: null, tipo: "paquete", destinatario: "Laura M.", remitente: "Tienda Ejemplo", llego: "2026-12-11T07:50:00-05:00" },
  { id: "enc-6", unidadId: "B-302", tipo: "paquete", remitente: "Tienda Ejemplo", llego: "2026-12-10T12:00:00-05:00", entregada: { a: "Sofía Castro", hora: "2026-12-11T07:30:00-05:00", como: "codigo" } },
];

export const porEntregar = (l: Encomienda[]) => l.filter((e) => !e.entregada);

/** Cuántas quedan por entregar: va en el resumen del cambio de turno (F9). */
export const encomiendasPorEntregar = () => porEntregar(encomiendasIniciales).length;

/* Cambios de la demo: funciones puras sobre la lista, las usa el almacén compartido (`@/lib/demo/store`). */

/** Marca como entregadas las encomiendas `ids`. */
export const marcarEntregadas = (l: Encomienda[], ids: string[], entregada: NonNullable<Encomienda["entregada"]>) =>
  l.map((e) => (ids.includes(e.id) ? { ...e, entregada } : e));

/** Deshace una entrega: las encomiendas `ids` vuelven a «Por entregar». */
export const deshacerEntrega = (l: Encomienda[], ids: string[]) =>
  l.map((e) => (ids.includes(e.id) ? { ...e, entregada: undefined } : e));

/** Resuelve una «sin unidad»: queda asignada a `unidadId`. */
export const asignarUnidad = (l: Encomienda[], id: string, unidadId: string) => l.map((e) => (e.id === id ? { ...e, unidadId } : e));
