/**
 * F9a · Panel de reglas (A8). Los nombres de las reglas de mora son únicos en todo el producto.
 * Los valores de partida salen de `conjunto.reglas`; el historial es inventado.
 */
import { conjunto } from "@/data";
import { MORA_DOS_CUOTAS, MORA_UNA_CUOTA } from "@/data/escenarios";

export type Riesgo = "bajo" | "alto";
export type Categoria = "Accesos" | "Mora" | "Reservas" | "Vehículos" | "Avisos";

export type Interruptor = {
  tipo: "interruptor";
  id: string;
  categoria: Categoria;
  nombre: string;
  /** Qué hace, en una frase. */
  descripcion: string;
  activa: boolean;
  riesgo: Riesgo;
  /** Advertencia legal en palabras simples (solo si el riesgo es alto). */
  advertencia?: string;
  /** Si la regla afecta a unidades en mora, se muestra cuántas hoy. */
  afectaMora?: boolean;
  /** Lo que pasa con lo que ya está en curso al activarla. */
  enCurso?: string;
  /** Si bloquea algo o solo muestra una nota (cambia los textos de la confirmación). */
  efecto?: "bloqueo" | "nota";
  /** Segunda confirmación obligatoria, además del reglamento (datos personales). */
  autorizacion?: string;
};

export type Parametro = {
  tipo: "parametro";
  id: string;
  categoria: Categoria;
  nombre: string;
  descripcion: string;
  valor: number;
  opciones: number[];
  unidad: (n: number) => string;
};

export type Regla = Interruptor | Parametro;

const r = conjunto.reglas;

export const reglasIniciales: Regla[] = [
  {
    tipo: "interruptor",
    id: "vibrar-porteria",
    categoria: "Accesos",
    nombre: "Vibrar con el resultado en portería",
    descripcion: "En celular, el equipo de portería vibra una vez si la persona entra y dos si no.",
    activa: true,
    riesgo: "bajo",
  },
  {
    tipo: "interruptor",
    id: "documento-visitante",
    categoria: "Accesos",
    nombre: "Pedir documento al visitante",
    descripcion: "El residente escribe el documento al registrar la visita y portería lo compara.",
    activa: r.exigirDocumentoVisitante,
    riesgo: "bajo",
  },
  {
    tipo: "parametro",
    id: "cupo-visitantes",
    categoria: "Accesos",
    nombre: "Cupos de parqueadero para visitantes",
    descripcion: "Cuando se llenan, el visitante entra a pie.",
    valor: r.cupoParqueaderoVisitantes,
    opciones: [0, 2, 4, 6, 8, 10, 12],
    unidad: (n) => (n === 1 ? "1 cupo" : `${n} cupos`),
  },
  {
    tipo: "parametro",
    id: "duracion-visita",
    categoria: "Accesos",
    nombre: "Duración máxima de una visita",
    descripcion: "El residente puede extenderla hasta este límite desde la entrada.",
    valor: r.duracionMaximaVisitaHoras,
    opciones: [4, 8, 12, 24],
    unidad: (n) => `${n} horas`,
  },
  {
    tipo: "interruptor",
    id: "bloquear-visitantes",
    categoria: "Mora",
    nombre: "Bloquear visitantes por mora",
    descripcion: "Las unidades en mora no pueden registrar visitantes nuevos.",
    activa: r.bloquearVisitantesPorMora,
    riesgo: "alto",
    afectaMora: true,
    efecto: "bloqueo",
    advertencia: "Restringir el acceso de visitantes puede ir contra la ley si el reglamento no lo prevé. Las urgencias (salud, policía, bomberos) entran siempre: portería las registra con su motivo.",
    enCurso: "Las visitas que ya están adentro siguen. El bloqueo aplica a las entradas nuevas.",
  },
  {
    tipo: "interruptor",
    id: "nota-mora-porteria",
    categoria: "Mora",
    nombre: "Mostrar nota de mora en portería",
    descripcion: "Portería ve «Comunicarse con la administración», nunca el monto.",
    activa: r.mostrarNotaMoraEnPorteria,
    riesgo: "alto",
    afectaMora: true,
    efecto: "nota",
    advertencia: "La mora es un dato personal (Ley 1581). Mostrarla a portería solo vale si el reglamento lo prevé y los residentes lo autorizaron.",
    autorizacion: "Los residentes autorizaron que portería vea esta nota",
  },
  {
    tipo: "parametro",
    id: "cuotas-para-bloquear",
    categoria: "Mora",
    nombre: "Cuotas vencidas para bloquear",
    descripcion: "Las reglas de mora aplican desde este número de cuotas vencidas.",
    valor: r.cuotasVencidasParaBloqueo,
    opciones: [1, 2, 3, 4, 6],
    unidad: (n) => (n === 1 ? "1 cuota" : `${n} cuotas`),
  },
  {
    tipo: "interruptor",
    id: "bloquear-reservas",
    categoria: "Reservas",
    nombre: "Bloquear reservas por mora",
    descripcion: "Las unidades en mora no pueden reservar zonas comunes como el salón social o la BBQ.",
    activa: r.bloquearReservasPorMora,
    riesgo: "bajo",
    afectaMora: true,
    efecto: "bloqueo",
    enCurso: "Las reservas ya hechas se mantienen.",
  },
  {
    tipo: "interruptor",
    id: "alerta-vehiculos",
    categoria: "Vehículos",
    nombre: "Avisar si una unidad tiene más vehículos que parqueaderos",
    descripcion: "La alerta aparece al revisar el vehículo. No bloquea el registro.",
    activa: true,
    riesgo: "bajo",
  },
  {
    tipo: "parametro",
    id: "aviso-previo",
    categoria: "Avisos",
    nombre: "Aviso antes de un bloqueo",
    descripcion: "Le avisamos al residente por la app y por correo antes de aplicar un bloqueo por mora.",
    valor: r.diasAvisoPrevioBloqueo,
    opciones: [3, 5, 8, 10],
    unidad: (n) => `${n} días antes`,
  },
];

export const categorias: Categoria[] = ["Accesos", "Mora", "Reservas", "Vehículos", "Avisos"];

/** Unidades que una regla de mora afecta hoy, según cuántas cuotas vencidas bloquean. */
export function afectadas(cuotas: number): string[] {
  if (cuotas <= 1) return [...MORA_DOS_CUOTAS, ...MORA_UNA_CUOTA].toSorted();
  if (cuotas === 2) return [...MORA_DOS_CUOTAS];
  return [];
}

export type Cambio = { id: string; fecha: string; regla: string; cambio: string; quien: string };

/** Historial inventado: del más reciente al más antiguo. */
export const historialInicial: Cambio[] = [
  { id: "h-6", fecha: "2026-12-02T16:20:00-05:00", regla: "Bloquear reservas por mora", cambio: "Activada", quien: "Marcela Ríos" },
  { id: "h-5", fecha: "2026-12-02T16:18:00-05:00", regla: "Bloquear reservas por mora", cambio: "Desactivada", quien: "Marcela Ríos" },
  { id: "h-4", fecha: "2026-11-20T09:05:00-05:00", regla: "Cupos de parqueadero para visitantes", cambio: "De 4 cupos a 6 cupos", quien: "Marcela Ríos" },
  { id: "h-3", fecha: "2026-11-03T11:40:00-05:00", regla: "Bloquear reservas por mora", cambio: "Activada", quien: "Marcela Ríos" },
  { id: "h-2", fecha: "2026-10-15T08:30:00-05:00", regla: "Cuotas vencidas para bloquear", cambio: "Quedó en 2 cuotas", quien: "Marcela Ríos" },
  { id: "h-1", fecha: "2026-10-15T08:20:00-05:00", regla: "Duración máxima de una visita", cambio: "Quedó en 24 horas", quien: "Marcela Ríos" },
];
