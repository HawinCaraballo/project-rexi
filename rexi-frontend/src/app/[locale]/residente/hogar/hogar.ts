/**
 * Escenarios de Inicio (C1) y Mi hogar (C6) para los wireframes de F6.
 * El núcleo familiar y la segunda unidad son *Supuesto*: los datos de ejemplo no los traen.
 */
import { AHORA, residentes, type Residente } from "@/data";
import { USE_DEMO_DATA } from "@/lib/constants";

const residentePorIdSeguro = (id: string): Residente => residentes.find((r) => r.id === id)!;

export type Escenario = "vive" | "arrienda" | "gracia" | "arrendatario" | "varias";

export interface Hogar {
  yo: Residente;
  unidad: string;
  /** Otras unidades del mismo propietario (selector de unidad). */
  otras: string[];
  familia: { nombre: string; documento: string }[];
  arrendatario?: Residente & { finContrato: string };
  /** Primeros pasos ya hechos. */
  hechos: Paso[];
}

export type Paso = "vehiculo" | "familia" | "arrendatario";

const familiaA103 = [
  { nombre: "Tomás Herazo Montes", documento: "TI 9900000401" },
  { nombre: "Elena Montes Ríos", documento: "CC 9900000402" },
];

export function hogarDe(e: Escenario): Hogar {
  switch (e) {
    case "arrienda":
    case "gracia": {
      const tenant = residentePorIdSeguro("res-a-A-301");
      return {
        yo: residentePorIdSeguro("res-p-A-301"),
        unidad: "A-301",
        otras: [],
        familia: [],
        arrendatario: { ...tenant, finContrato: e === "gracia" ? "2026-12-09" : tenant.finContrato! },
        hechos: ["arrendatario"],
      };
    }
    case "arrendatario":
      return { yo: residentePorIdSeguro("res-a-A-301"), unidad: "A-301", otras: [], familia: [], hechos: [] };
    case "varias":
      return { yo: residentePorIdSeguro("res-p-A-103"), unidad: "A-103", otras: ["B-104"], familia: familiaA103, hechos: ["familia"] };
    default:
      return { yo: residentePorIdSeguro("res-p-A-103"), unidad: "A-103", otras: [], familia: familiaA103, hechos: ["familia"] };
  }
}

/** Días entre hoy y una fecha (negativo si ya pasó). */
export function diasHasta(dia: string): number {
  // Con la API cuenta desde hoy en Bogotá; en la demo, desde el día fijo de los datos de ejemplo.
  const base = USE_DEMO_DATA ? AHORA.slice(0, 10) : new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" });
  const hoy = new Date(`${base}T12:00:00-05:00`).getTime();
  return Math.round((new Date(`${dia}T12:00:00-05:00`).getTime() - hoy) / 86_400_000);
}

export function sumarDias(dia: string, n: number): string {
  const d = new Date(`${dia}T12:00:00-05:00`);
  d.setDate(d.getDate() + n);
  return d.toISOString().slice(0, 10);
}

/** Días de gracia después del fin del contrato (F6). */
export const GRACIA = 3;
/** Días antes del fin en que se avisa (F6). */
export const AVISO = 7;

export const escenarios = [
  { value: "vive", label: "Propietario que vive ahí" },
  { value: "arrienda", label: "Propietario que arrienda" },
  { value: "gracia", label: "Contrato en días de gracia" },
  { value: "arrendatario", label: "Arrendatario" },
  { value: "varias", label: "Varias unidades" },
];

export function escenarioDe(v: string | undefined): Escenario {
  return escenarios.some((e) => e.value === v) ? (v as Escenario) : "vive";
}
