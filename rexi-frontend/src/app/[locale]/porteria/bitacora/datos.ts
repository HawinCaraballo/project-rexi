/** B4 · Bitácora del turno de Jorge Díaz (inventada). Solo lectura: nada se edita ni se borra. */
export type Evento = {
  id: string;
  hora: string;
  tipo: "entrada" | "salida" | "negada" | "residente" | "correccion" | "urgencia" | "encomienda";
  quien: string;
  unidad: string;
  nota?: string;
  /** Registrado sin conexión y sincronizado después. */
  sinConexion?: boolean;
  /** Registrado sin conexión y aún en este equipo: se envía al volver internet (E5). */
  porSincronizar?: boolean;
};

export const textoEvento: Record<Evento["tipo"], string> = {
  entrada: "Entrada",
  salida: "Salida",
  negada: "Entrada negada",
  residente: "Entrada de residente",
  correccion: "Corrección",
  urgencia: "Urgencia",
  encomienda: "Encomienda entregada",
};

export const bitacora: Evento[] = [
  // F5 (M10): la corrección no borra el registro original; queda como uno nuevo con su motivo.
  { id: "e-11", hora: "2026-12-11T09:58:00-05:00", tipo: "correccion", quien: "Mensajería Ejemplo | KLM58E", unidad: "A-201", nota: "Salida de las 9:31 anulada. Motivo: se marcó otro vehículo" },
  // F9a: urgencia con el bloqueo por mora activo, con motivo.
  { id: "e-10", hora: "2026-12-11T09:55:00-05:00", tipo: "urgencia", quien: "Ambulancia | Salud", unidad: "A-303", nota: "Se avisó a la administración" },
  { id: "e-9", hora: "2026-12-11T09:52:00-05:00", tipo: "entrada", quien: "Camila Ortiz | QR", unidad: "B-402", nota: "Visita hasta las 13:52" },
  { id: "e-8", hora: "2026-12-11T09:31:00-05:00", tipo: "salida", quien: "Mensajería Ejemplo | KLM58E", unidad: "A-201" },
  { id: "e-7", hora: "2026-12-11T09:10:00-05:00", tipo: "residente", quien: "RTX482", unidad: "A-203", nota: "Vehículo sin aprobar. Se avisó a la administración" },
  { id: "e-6", hora: "2026-12-11T08:44:00-05:00", tipo: "negada", quien: "Visitante sin registro", unidad: "A-404", nota: "La unidad no contestó" },
  { id: "e-5", hora: "2026-12-11T08:15:00-05:00", tipo: "entrada", quien: "Luis Vargas | Llamada", unidad: "B-101", nota: "Autorizada por llamada" },
  { id: "e-4", hora: "2026-12-11T07:12:00-05:00", tipo: "entrada", quien: "Pedro Gómez | QR", unidad: "A-302", nota: "QR cancelado. Quedó para revisión de la administración", sinConexion: true },
  { id: "e-3", hora: "2026-12-11T07:05:00-05:00", tipo: "residente", quien: "ABC123", unidad: "A-101", sinConexion: true },
  { id: "e-2", hora: "2026-12-11T06:40:00-05:00", tipo: "salida", quien: "DEF456", unidad: "A-203", sinConexion: true },
];

/** E5: registros hechos sin conexión que esperan internet (inventados). */
export const porSincronizar: Evento[] = [
  { id: "p-3", hora: "2026-12-11T10:12:00-05:00", tipo: "entrada", quien: "Sandra Milena Ruiz | Llamada", unidad: "B-203", porSincronizar: true },
  { id: "p-2", hora: "2026-12-11T10:08:00-05:00", tipo: "salida", quien: "Camila Ortiz | QR", unidad: "B-402", porSincronizar: true },
  { id: "p-1", hora: "2026-12-11T10:03:00-05:00", tipo: "residente", quien: "ABC123", unidad: "A-101", porSincronizar: true },
];
