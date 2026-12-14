/**
 * Visitas con QR de ejemplo (F4, F5). "Ahora" es el Viernes 11 de Diciembre
 * de 2026 a las 10:00 (AHORA en conjunto.ts). Nombres, documentos y códigos
 * son inventados.
 */
import { AHORA, conjunto } from "./conjunto";
import { residentePrincipal } from "./residentes";
import type { DiaSemana, EstadoQR, Visita } from "./tipos";

function visita(
  datos: Omit<Visita, "conjuntoId" | "residenteId" | "cancelada" | "codigoQR"> &
    Partial<Pick<Visita, "conjuntoId" | "cancelada">>,
): Visita {
  return {
    conjuntoId: conjunto.id,
    cancelada: false,
    ...datos,
    residenteId: residentePrincipal(datos.unidadId).id,
    codigoQR: `rexi:visita:${datos.id}`,
  };
}

export const visitas: Visita[] = [
  // QR vigente: llega hoy en carro, aún no entra.
  visita({
    id: "vis-01", unidadId: "A-101", tipo: "puntual", nombreVisitante: "Rosa Elena Galván",
    placa: "FGH321", codigoCorto: "K7P2Q9",
    inicio: "2026-12-11T09:00:00-05:00", fin: "2026-12-11T18:00:00-05:00",
  }),
  // QR vigente y ya adentro, a pie.
  visita({
    id: "vis-02", unidadId: "A-302", tipo: "puntual", nombreVisitante: "Hernán Darío Pupo",
    codigoCorto: "M3T8W1",
    inicio: "2026-12-11T08:00:00-05:00", fin: "2026-12-11T14:00:00-05:00",
    entrada: "2026-12-11T08:25:00-05:00",
  }),
  // QR vencido (fue ayer).
  visita({
    id: "vis-03", unidadId: "B-203", tipo: "puntual", nombreVisitante: "Marta Cecilia Lambraño",
    codigoCorto: "Z4R6N2",
    inicio: "2026-12-10T15:00:00-05:00", fin: "2026-12-10T20:00:00-05:00",
  }),
  // Vencida con el carro adentro: alerta en B2, sin sanción (F4).
  visita({
    id: "vis-04", unidadId: "B-401", tipo: "puntual", nombreVisitante: "Wilmer José Agámez",
    placa: "TPL908", codigoCorto: "H2D5V7",
    inicio: "2026-12-10T09:00:00-05:00", fin: "2026-12-11T09:00:00-05:00",
    entrada: "2026-12-10T09:12:00-05:00",
  }),
  // Frecuente vigente: Lunes a Viernes, 7:00–17:00.
  visita({
    id: "vis-05", unidadId: "A-204", tipo: "frecuente", nombreVisitante: "Edilsa María Causil",
    codigoCorto: "Q8S1L4",
    inicio: "2026-11-02T07:00:00-05:00",
    franja: { dias: [1, 2, 3, 4, 5], desde: "07:00", hasta: "17:00" },
    entrada: "2026-12-11T07:05:00-05:00",
  }),
  // Frecuente fuera de horario: solo sábados.
  visita({
    id: "vis-06", unidadId: "B-304", tipo: "frecuente", nombreVisitante: "Arnulfo Peña Ricardo",
    codigoCorto: "C6F9B3",
    inicio: "2026-11-07T08:00:00-05:00",
    franja: { dias: [6], desde: "08:00", hasta: "12:00" },
  }),
  // Frecuente vencido: su fecha de fin ya pasó.
  visita({
    id: "vis-07", unidadId: "A-403", tipo: "frecuente", nombreVisitante: "Liliana Patricia Hoyos",
    codigoCorto: "W1Y7K5",
    inicio: "2026-09-01T07:00:00-05:00",
    franja: { dias: [1, 3, 5], desde: "08:00", hasta: "16:00", fechaFin: "2026-11-30" },
  }),
  // Cancelado por el residente: deja de servir al instante.
  visita({
    id: "vis-08", unidadId: "B-101", tipo: "puntual", nombreVisitante: "Gustavo Adolfo Sena",
    codigoCorto: "P5G3X8", cancelada: true,
    inicio: "2026-12-11T11:00:00-05:00", fin: "2026-12-11T13:00:00-05:00",
  }),
  // Aún no vigente: empieza a las 15:00.
  visita({
    id: "vis-09", unidadId: "A-303", tipo: "puntual", nombreVisitante: "Yesenia Patricia Ortega",
    placa: "DRM556", codigoCorto: "N9J2T6",
    inicio: "2026-12-11T15:00:00-05:00", fin: "2026-12-11T22:00:00-05:00",
  }),
  // QR de otro conjunto.
  visita({
    id: "vis-10", unidadId: "B-202", tipo: "puntual", nombreVisitante: "Álvaro Enrique Tous",
    codigoCorto: "R2V4M8", conjuntoId: "conj-otro",
    inicio: "2026-12-11T09:00:00-05:00", fin: "2026-12-11T17:00:00-05:00",
  }),
];

/**
 * Punto 8: historial inventado de Noviembre (visitas que ya entraron y salieron), para que
 * «Vencidos» tenga más de una página. Nombres y códigos son inventados; los códigos empiezan por X.
 */
const NOMBRES = ["Diana", "Rubén", "Claudia", "Fabio", "Ingrid", "Jairo", "Leidy", "Néstor", "Olga", "Ramiro", "Sandra", "Tomás"];
const APELLIDOS = ["Arrieta", "Benítez", "Cuadrado", "Durango", "Espitia", "Fuentes", "Galeano", "Herazo", "Imbett", "Julio", "Negrete"];
const CODIGO = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
for (let i = 0; i < 22; i++) {
  const dia = String(2 + i).padStart(2, "0");
  visitas.push(
    visita({
      id: `vis-h${String(i + 1).padStart(2, "0")}`,
      unidadId: i % 2 ? "A-101" : "B-203",
      tipo: "puntual",
      nombreVisitante: `${NOMBRES[i % NOMBRES.length]} ${APELLIDOS[(i * 5) % APELLIDOS.length]}`,
      codigoCorto: `X${CODIGO[i % 32]}${CODIGO[(i * 7) % 32]}${CODIGO[(i * 3 + 5) % 32]}${CODIGO[(i * 11) % 32]}${CODIGO[(i + 9) % 32]}`,
      inicio: `2026-11-${dia}T14:00:00-05:00`,
      fin: `2026-11-${dia}T20:00:00-05:00`,
      entrada: `2026-11-${dia}T14:20:00-05:00`,
      salida: `2026-11-${dia}T17:40:00-05:00`,
    }),
  );
}

const MS_HORA = 3_600_000;

/** Día de la semana y minutos del día en Bogotá (UTC-5, sin horario de verano). */
function horaBogota(iso: string): { dia: DiaSemana; minutos: number; fecha: string } {
  const local = new Date(new Date(iso).getTime() - 5 * MS_HORA);
  return {
    dia: local.getUTCDay() as DiaSemana,
    minutos: local.getUTCHours() * 60 + local.getUTCMinutes(),
    fecha: local.toISOString().slice(0, 10),
  };
}

function aMinutos(hhmm: string): number {
  const [h, m] = hhmm.split(":").map(Number);
  return h * 60 + m;
}

/** Lo que ve portería al escanear el QR (F4 · B1). */
export function estadoQR(v: Visita, ahora: string = AHORA): EstadoQR {
  if (v.conjuntoId !== conjunto.id) return "otro_conjunto";
  if (v.cancelada) return "cancelado";
  const t = new Date(ahora).getTime();
  if (t < new Date(v.inicio).getTime()) return "aun_no_vigente";

  if (v.tipo === "puntual") {
    return v.fin && t > new Date(v.fin).getTime() ? "vencido" : "vigente";
  }

  const franja = v.franja!;
  const ya = horaBogota(ahora);
  if (franja.fechaFin && ya.fecha > franja.fechaFin) return "vencido";
  const dentro =
    franja.dias.includes(ya.dia) &&
    ya.minutos >= aMinutos(franja.desde) &&
    ya.minutos <= aMinutos(franja.hasta);
  return dentro ? "vigente" : "fuera_de_horario";
}

export function estaAdentro(v: Visita): boolean {
  return Boolean(v.entrada) && !v.salida;
}

/** B2 · En el conjunto ahora: visitas adentro, con las vencidas marcadas. */
/** `lista`: las visitas del almacén de la demo (`useDemo().visitas`); sin ella, las de ejemplo. */
export function visitasAdentro(ahora: string = AHORA, lista: Visita[] = visitas): { visita: Visita; vencida: boolean }[] {
  return lista
    .filter(estaAdentro)
    .map((v) => ({ visita: v, vencida: estadoQR(v, ahora) === "vencido" }));
}

/** Cupos de visitantes ocupados: visitas adentro con vehículo. */
export function cuposOcupados(lista: Visita[] = visitas): number {
  return lista.filter((v) => estaAdentro(v) && v.placa).length;
}

export function visitaPorCodigo(codigo: string, lista: Visita[] = visitas): Visita | undefined {
  const c = codigo.trim().toUpperCase();
  return lista.find((v) => v.codigoCorto === c || v.codigoQR === codigo.trim());
}
