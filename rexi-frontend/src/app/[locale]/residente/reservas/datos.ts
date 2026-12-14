/**
 * F7b · Zonas comunes y reservas. Todo es inventado: zonas, reglas, horarios y reservas.
 * Sin cobro en el MVP 1. "Bloquear reservas por mora" sale del panel de reglas (F9).
 */
import { AHORA, conjunto, residentePrincipal, resumenCuenta } from "@/data";

/** La unidad del residente que navega el prototipo (la misma de Inicio y Mi hogar). */
export const MI_UNIDAD = "A-103";
const yo = residentePrincipal(MI_UNIDAD).nombre;

export type Zona = {
  id: string;
  nombre: string;
  /** Hora de apertura y cierre, igual todos los días (en A6 se edita por día). */
  abre: number;
  cierra: number;
  /** Horas por bloque. */
  bloque: number;
  capacidad: number;
  /** Días de antelación mínima. */
  antelacion: number;
  /** Horas antes del inicio para cancelar. */
  cancelarHasta: number;
  maximoMes: number;
  requiereAprobacion: boolean;
  /** Días que no se abre: 0 = Domingo. */
  cerradoDias: number[];
};

export const zonas: Zona[] = [
  { id: "salon", nombre: "Salón social", abre: 10, cierra: 22, bloque: 4, capacidad: 60, antelacion: 3, cancelarHasta: 48, maximoMes: 1, requiereAprobacion: true, cerradoDias: [1] },
  { id: "bbq", nombre: "Zona BBQ", abre: 12, cierra: 21, bloque: 3, capacidad: 20, antelacion: 1, cancelarHasta: 24, maximoMes: 2, requiereAprobacion: false, cerradoDias: [] },
  { id: "cancha", nombre: "Cancha múltiple", abre: 6, cierra: 21, bloque: 1, capacidad: 12, antelacion: 0, cancelarHasta: 2, maximoMes: 8, requiereAprobacion: false, cerradoDias: [] },
];

export const zonaPorId = (id: string) => zonas.find((z) => z.id === id);

export type EstadoReserva = "confirmada" | "pendiente" | "rechazada" | "cancelada";

export type Reserva = {
  id: string;
  zonaId: string;
  unidadId: string;
  /** Quién la hizo (el arrendatario también puede: queda a nombre de la unidad). */
  quien: string;
  dia: string;
  hora: number;
  personas: number;
  nota?: string;
  estado: EstadoReserva;
  motivo?: string;
  creada: string;
};

export const reservasIniciales: Reserva[] = [
  { id: "res-1", zonaId: "bbq", unidadId: MI_UNIDAD, quien: yo, dia: "2026-12-13", hora: 15, personas: 12, estado: "confirmada", creada: "2026-12-08T19:00:00-05:00" },
  { id: "res-2", zonaId: "salon", unidadId: MI_UNIDAD, quien: yo, dia: "2026-12-20", hora: 18, personas: 40, nota: "Cumpleaños", estado: "pendiente", creada: "2026-12-10T20:10:00-05:00" },
  { id: "res-3", zonaId: "cancha", unidadId: MI_UNIDAD, quien: yo, dia: "2026-12-05", hora: 7, personas: 10, estado: "confirmada", creada: "2026-12-04T08:00:00-05:00" },
  { id: "res-4", zonaId: "bbq", unidadId: MI_UNIDAD, quien: yo, dia: "2026-11-22", hora: 12, personas: 8, estado: "cancelada", motivo: "Cancelaste la reserva", creada: "2026-11-15T10:00:00-05:00" },
  { id: "res-10", zonaId: "salon", unidadId: MI_UNIDAD, quien: yo, dia: "2026-11-28", hora: 18, personas: 45, estado: "rechazada", motivo: "Rechazada por la administración: el salón estaba en mantenimiento esa fecha", creada: "2026-11-20T09:00:00-05:00" },
  { id: "res-11", zonaId: "salon", unidadId: MI_UNIDAD, quien: yo, dia: "2026-11-08", hora: 14, personas: 30, estado: "cancelada", motivo: "Se canceló sola: la administración no respondió a tiempo", creada: "2026-11-01T09:00:00-05:00" },
  { id: "res-5", zonaId: "bbq", unidadId: "B-101", quien: residentePrincipal("B-101").nombre, dia: "2026-12-13", hora: 12, personas: 15, estado: "confirmada", creada: "2026-12-09T09:00:00-05:00" },
  { id: "res-6", zonaId: "salon", unidadId: "A-104", quien: residentePrincipal("A-104").nombre, dia: "2026-12-19", hora: 18, personas: 50, estado: "confirmada", creada: "2026-12-01T09:00:00-05:00" },
  { id: "res-7", zonaId: "salon", unidadId: "B-301", quien: residentePrincipal("B-301").nombre, dia: "2026-12-27", hora: 14, personas: 30, nota: "Primera comunión", estado: "pendiente", creada: "2026-12-11T08:30:00-05:00" },
  { id: "res-8", zonaId: "cancha", unidadId: "B-203", quien: residentePrincipal("B-203").nombre, dia: "2026-12-12", hora: 7, personas: 10, estado: "confirmada", creada: "2026-12-10T07:00:00-05:00" },
  { id: "res-9", zonaId: "salon", unidadId: "A-302", quien: residentePrincipal("A-302").nombre, dia: "2026-12-15", hora: 14, personas: 25, estado: "pendiente", creada: "2026-12-09T18:00:00-05:00" },
];

/** Fechas bloqueadas por mantenimiento o evento del conjunto (A6). */
export type Bloqueo = { id: string; zonaId: string; desde: string; hasta: string; motivo: string };
export const mantenimiento: Bloqueo[] = [{ id: "blq-1", zonaId: "salon", desde: "2026-12-16", hasta: "2026-12-16", motivo: "Pintura del salón" }];

export const HOY = AHORA.slice(0, 10);

export function sumarDiasISO(dia: string, n: number): string {
  const d = new Date(`${dia}T12:00:00-05:00`);
  d.setDate(d.getDate() + n);
  return d.toISOString().slice(0, 10);
}

export function diasEntre(a: string, b: string): number {
  return Math.round((new Date(`${b}T12:00:00-05:00`).getTime() - new Date(`${a}T12:00:00-05:00`).getTime()) / 86_400_000);
}

const dias = ["Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb"];
export const diaSemana = (dia: string) => new Date(`${dia}T12:00:00-05:00`).getDay();
export const nombreDia = (dia: string) => dias[diaSemana(dia)];

export function bloquesDe(z: Zona): number[] {
  const l: number[] = [];
  for (let h = z.abre; h + z.bloque <= z.cierra; h += z.bloque) l.push(h);
  return l;
}

export const textoHora = (h: number) => `${h}:00`;

const nombresDia = ["domingos", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "sábados"];
/** «Cierra los Lunes», «Cierra los Lunes y Martes». */
export function textoCerrado(z: Zona): string | undefined {
  if (!z.cerradoDias.length) return undefined;
  const n = z.cerradoDias.toSorted((a, b) => ((a + 6) % 7) - ((b + 6) % 7)).map((d) => nombresDia[d]);
  return `Cierra los ${n.length === 1 ? n[0] : `${n.slice(0, -1).join(", ")} y ${n.at(-1)}`}`;
}
export const textoBloque = (z: Zona, h: number) => `${textoHora(h)} a ${textoHora(h + z.bloque)}`;

export const activa = (r: Reserva) => r.estado === "confirmada" || r.estado === "pendiente";

/** Estado de un bloque para quien reserva. */
export function estadoBloque(z: Zona, dia: string, hora: number, lista: Reserva[]): "libre" | "ocupado" | "cerrado" {
  if (z.cerradoDias.includes(diaSemana(dia)) || mantenimiento.some((m) => m.zonaId === z.id && dia >= m.desde && dia <= m.hasta)) return "cerrado";
  if (dia === HOY && hora <= Number(AHORA.slice(11, 13))) return "cerrado";
  return lista.some((r) => r.zonaId === z.id && r.dia === dia && r.hora === hora && activa(r)) ? "ocupado" : "libre";
}

/** Regla que el bloque no cumple, en palabras simples; undefined si cumple todas. */
export function reglaIncumplida(z: Zona, dia: string, unidadId: string, lista: Reserva[]): string | undefined {
  // El máximo mensual va primero: si ya se usó, ningún día de ese mes sirve.
  const mes = dia.slice(0, 7);
  const usadas = lista.filter((r) => r.zonaId === z.id && r.unidadId === unidadId && r.dia.slice(0, 7) === mes && activa(r)).length;
  if (usadas >= z.maximoMes) return `Tu unidad ya tiene ${usadas === 1 ? "1 reserva" : `${usadas} reservas`} de esta zona en ${["Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"][Number(mes.slice(5)) - 1]}. El máximo es ${z.maximoMes}.`;
  const faltan = diasEntre(HOY, dia);
  if (faltan < z.antelacion) return `Esta zona se reserva con ${z.antelacion === 1 ? "1 día" : `${z.antelacion} días`} de antelación. Prueba desde el ${fechaDia(sumarDiasISO(HOY, z.antelacion))}.`;
  return undefined;
}

export function fechaDia(dia: string): string {
  const d = new Date(`${dia}T12:00:00-05:00`);
  return `${nombreDia(dia)} ${d.getDate()} de ${["Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"][d.getMonth()]}`;
}

/** Bloqueo de reservas por mora: solo si la regla está activa (F9) y la unidad tiene las cuotas vencidas que bloquean. */
export const bloqueadaPorMora = (unidadId: string) => conjunto.reglas.bloquearReservasPorMora && resumenCuenta(unidadId).bloqueosActivos;

/** Si la cancela ahora, ¿está dentro del plazo? */
export function puedeCancelar(r: Reserva): boolean {
  const z = zonaPorId(r.zonaId)!;
  const inicio = new Date(`${r.dia}T${String(r.hora).padStart(2, "0")}:00:00-05:00`).getTime();
  return activa(r) && inicio - new Date(AHORA).getTime() > z.cancelarHasta * 3_600_000;
}

/** Una pendiente sin respuesta se cancela sola 24 h antes de empezar. */
export const venceAprobacion = (r: Reserva) => sumarDiasISO(r.dia, -1);

export const textoEstadoReserva: Record<EstadoReserva, string> = {
  confirmada: "Confirmada",
  pendiente: "Pendiente de aprobación",
  rechazada: "Rechazada",
  cancelada: "Cancelada",
};
