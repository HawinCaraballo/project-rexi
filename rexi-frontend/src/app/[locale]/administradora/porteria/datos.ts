/**
 * F9b · Vigilantes y turnos. Todo es inventado: nombres, documentos, empresas y PIN.
 * Supuesto: el PIN es de 6 dígitos; el método de ingreso seguro lo confirma ingeniería.
 */
export type EstadoVigilante = "activo" | "pin_temporal" | "bloqueado" | "dado_de_baja";

export type Vigilante = {
  id: string;
  nombre: string;
  usuario: string;
  documento: string;
  celular: string;
  empresa: string;
  estado: EstadoVigilante;
};

export type Turno = {
  id: string;
  vigilanteId: string;
  abrio: string;
  cerro?: string;
  /** Cómo se cerró: lo hizo el vigilante o se cerró solo cuando entró otro. */
  cierre?: "vigilante" | "cambio_de_usuario";
};

export const vigilantes: Vigilante[] = [
  { id: "vig-1", nombre: "Jorge Díaz Petro", usuario: "jdiaz", documento: "1.067.000.111", celular: "300 000 0111", empresa: "Seguridad Ficticia Ltda.", estado: "activo" },
  { id: "vig-2", nombre: "Carlos Mendoza Ruiz", usuario: "cmendoza", documento: "1.067.000.222", celular: "300 000 0222", empresa: "Seguridad Ficticia Ltda.", estado: "activo" },
  { id: "vig-3", nombre: "Yeison Arrieta Pérez", usuario: "yarrieta", documento: "1.067.000.333", celular: "300 000 0333", empresa: "Seguridad Ficticia Ltda.", estado: "pin_temporal" },
  { id: "vig-5", nombre: "Edwin Montes Lora", usuario: "emontes", documento: "1.067.000.555", celular: "300 000 0555", empresa: "Seguridad Ficticia Ltda.", estado: "bloqueado" },
  { id: "vig-4", nombre: "Ana Lucía Bula", usuario: "abula", documento: "1.067.000.444", celular: "300 000 0444", empresa: "Vigilancia de Ejemplo S. A. S.", estado: "dado_de_baja" },
];

export const turnos: Turno[] = [
  { id: "t-5", vigilanteId: "vig-1", abrio: "2026-12-11T06:00:00-05:00" },
  { id: "t-4", vigilanteId: "vig-2", abrio: "2026-12-10T18:00:00-05:00", cerro: "2026-12-11T06:00:00-05:00", cierre: "vigilante" },
  { id: "t-3", vigilanteId: "vig-1", abrio: "2026-12-10T06:00:00-05:00", cerro: "2026-12-10T18:02:00-05:00", cierre: "cambio_de_usuario" },
  { id: "t-2", vigilanteId: "vig-2", abrio: "2026-12-09T18:00:00-05:00", cerro: "2026-12-10T06:00:00-05:00", cierre: "vigilante" },
  { id: "t-1", vigilanteId: "vig-4", abrio: "2026-12-09T06:00:00-05:00", cerro: "2026-12-09T18:00:00-05:00", cierre: "vigilante" },
];

export const vigilantePorId = (id: string) => vigilantes.find((v) => v.id === id);

/** El que está de turno en el prototipo (encabezado de portería). */
export const deTurno = vigilantes[0];

export const textoEstadoVigilante: Record<EstadoVigilante, string> = {
  activo: "Activo",
  pin_temporal: "Falta cambiar el PIN",
  bloqueado: "Bloqueado por intentos",
  dado_de_baja: "Dado de baja",
};

/** Intentos de PIN antes de bloquear al usuario, y minutos que dura el bloqueo. */
export const INTENTOS_PIN = 5;
export const MINUTOS_BLOQUEO = 16;

/** PIN temporal de ejemplo (inventado): 6 dígitos. */
export const PIN_TEMPORAL = "482915";

/** Usuario a partir del nombre: inicial del nombre + primer apellido. */
/**
 * Usuario del vigilante: inicial del nombre y primer apellido, sin tildes.
 * *Supuesto*: con 4 palabras son dos nombres y dos apellidos (el apellido es la tercera);
 * con 2 o 3, el apellido es la segunda. Si ya existe, se le agrega un número.
 */
export function usuarioDe(nombre: string): string {
  const p = nombre
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .toLowerCase()
    .split(/\s+/)
    .filter(Boolean);
  const apellido = p.length >= 4 ? p[2] : p[1];
  return apellido ? `${p[0][0]}${apellido}` : (p[0] ?? "");
}

/** PIN fácil de adivinar: todos iguales o seguidos. */
export function pinDebil(pin: string): boolean {
  if (/^(\d)\1+$/.test(pin)) return true;
  const sube = "0123456789012345";
  const baja = "9876543210987654";
  return sube.includes(pin) || baja.includes(pin);
}
