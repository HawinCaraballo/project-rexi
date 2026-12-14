/**
 * Residentes de ejemplo: un propietario por unidad (40) y 10 arrendatarios.
 * Nombres, documentos, correos y teléfonos son inventados. Los correos usan
 * example.com, un dominio reservado que no pertenece a nadie.
 */
import { unidades } from "./conjunto";
import type { Residente } from "./tipos";

/** Unidades arrendadas: el propietario no vive ahí. */
export const UNIDADES_ARRENDADAS = [
  "A-102", "A-202", "A-301", "A-403", "A-504",
  "B-103", "B-203", "B-302", "B-401", "B-404",
] as const;

const NOMBRES_PROPIETARIOS = [
  "Valeria Montes Ríos", "Andrés Pacheco Lora", "Camila Herazo Díaz", "Julián Petro Arrieta",
  "Daniela Cogollo Vega", "Santiago Burgos Mejía", "Mariana Espitia Cano", "Felipe Doria Guzmán",
  "Laura Ramos Hoyos", "Sebastián Lugo Ortiz", "Natalia Tirado Suárez", "Mateo Villalba Rueda",
  "Paula Negrete Salas", "Nicolás Fuentes Bula", "Sara Pérez Contreras", "Tomás Galeano Peña",
  "Isabella Méndez Cuadrado", "Juan Pablo Ruiz Polo", "Gabriela Ochoa Benítez", "David Castaño Lambis",
  "Manuela Arteaga Pinto", "Samuel Vergara Lozano", "Lucía Romero Altamiranda", "Alejandro Sierra Banda",
  "Valentina Córdoba Avilez", "Martín Garcés Padilla", "Antonella Viloria Mora", "Emilio Paternina Cruz",
  "Juliana Torres Naranjo", "Simón Cabrales Rincón", "Carolina Bermúdez Lara", "Esteban Navarro Quintero",
  "Ana María Pineda Sáenz", "Ricardo Llorente Barrios", "Daniela Martelo Rivas", "Óscar Humanez Paz",
  "Melissa Durango Toro", "Héctor Sánchez Olmos", "Verónica Alean Medina", "Iván Jiménez Ospina",
];

const NOMBRES_ARRENDATARIOS = [
  "Luisa Fernanda Correa", "Kevin Andrés Mestra", "Diana Marcela Sotelo", "Jorge Iván Ballesteros",
  "Paola Andrea Cantillo", "Cristian David Oviedo", "Yuliana Pérez Ortega", "Fabián Enrique Royero",
  "Tatiana Lucía Begambre", "Brayan Steven Morelo",
];

function slugCorreo(nombre: string): string {
  return nombre
    .toLowerCase()
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .split(" ")
    .slice(0, 2)
    .join(".");
}

function documentoFicticio(n: number): string {
  return `CC 99${String(n).padStart(8, "0")}`;
}

function telefonoFicticio(n: number): string {
  return `+57 300 000 ${String(n).padStart(4, "0")}`;
}

const arrendadas: readonly string[] = UNIDADES_ARRENDADAS;

const propietarios: Residente[] = unidades.map((u, i) => ({
  id: `res-p-${u.id}`,
  unidadId: u.id,
  rol: "propietario",
  nombre: NOMBRES_PROPIETARIOS[i],
  documento: documentoFicticio(i + 1),
  correo: `${slugCorreo(NOMBRES_PROPIETARIOS[i])}@example.com`,
  telefono: telefonoFicticio(i + 1),
  // Dos propietarios todavía no han activado su invitación (F6, 7 días).
  estadoCuenta: u.id === "B-503" || u.id === "A-404" ? "invitado" : "activo",
  viveEnLaUnidad: !arrendadas.includes(u.id),
}));

const FINES_CONTRATO = [
  "2027-06-30", "2027-03-31", "2026-12-18", "2027-08-31", "2027-01-31",
  "2027-11-30", "2027-05-31", "2027-02-28", "2027-09-30", "2027-04-30",
];

const arrendatarios: Residente[] = UNIDADES_ARRENDADAS.map((unidadId, i) => ({
  id: `res-a-${unidadId}`,
  unidadId,
  rol: "arrendatario",
  nombre: NOMBRES_ARRENDATARIOS[i],
  documento: documentoFicticio(100 + i),
  correo: `${slugCorreo(NOMBRES_ARRENDATARIOS[i])}@example.com`,
  telefono: telefonoFicticio(100 + i),
  estadoCuenta: "activo",
  viveEnLaUnidad: true,
  // A-301 vence en 7 días: sirve para el aviso "Extender contrato" (F6).
  finContrato: FINES_CONTRATO[i],
}));

export const residentes: Residente[] = [...propietarios, ...arrendatarios];

export function residentesDeUnidad(unidadId: string): Residente[] {
  return residentes.filter((r) => r.unidadId === unidadId);
}

/** Quien vive en la unidad: el arrendatario si la unidad está arrendada. */
export function residentePrincipal(unidadId: string): Residente {
  const deLaUnidad = residentesDeUnidad(unidadId);
  return (
    deLaUnidad.find((r) => r.rol === "arrendatario") ??
    deLaUnidad.find((r) => r.rol === "propietario")!
  );
}
