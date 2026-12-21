/** E07 Reservas y zonas comunes: lo que responde la API (`api/v1/me/bookings` y `api/v1/complexes/{id}/booking-zones`). */
import type { EstadoReserva } from "@/app/[locale]/residente/reservas/datos";

export type BookingStatus = "confirmed" | "pending" | "rejected" | "cancelled";
export type BlockState = "free" | "taken" | "unavailable";

/** Día que la zona abre: `day` como `getDay()` (0 = domingo); horas de Colombia. */
export interface ZoneDay {
  day: number;
  opens: number;
  closes: number;
}

export interface Zone {
  id: string;
  name: string;
  capacity: number;
  blockHours: number;
  noticeDays: number;
  cancelHours: number;
  maxPerMonth: number;
  requiresApproval: boolean;
  schedule: ZoneDay[];
  /** Canon por reserva en pesos; 0 es sin canon. */
  canonAmount: number;
}

export interface MyBookingZones {
  unitId: string;
  blockedByArrears: boolean;
  arrearsSuspended: boolean;
  zones: Zone[];
}

/** La regla que incumple un día para la unidad; el texto lo arma la pantalla. */
export type BookingRule =
  | {
      kind: "maxPerMonth";
      used: number;
      max: number;
      month: number;
      noticeDays: number;
      from: null;
    }
  | {
      kind: "notice";
      used: number;
      max: number;
      month: number;
      noticeDays: number;
      from: string;
    };

export interface DayAvailability {
  date: string;
  rule: BookingRule | null;
  blocks: { hour: number; endHour: number; state: BlockState }[];
}

export interface ZoneAvailability {
  zoneId: string;
  days: DayAvailability[];
}

export interface Booking {
  id: string;
  zoneId: string;
  zone: string;
  unitId: string;
  unit: string;
  bookedBy: string;
  date: string;
  hour: number;
  endHour: number;
  people: number;
  note: string | null;
  status: BookingStatus;
  reason: string | null;
  cancelHours: number;
  canCancel: boolean;
  createdAt: string;
  /** Canon que se congeló al reservar; 0 es sin cobro. */
  fee: number;
}

export interface NewBooking {
  zoneId: string;
  date: string;
  hour: number;
  people: number;
  note?: string;
}

export interface Closure {
  id: string;
  zoneId: string;
  zone: string;
  from: string;
  to: string;
  reason: string;
}

export interface AdminZones {
  zones: Zone[];
  closures: Closure[];
}

export type ZoneInput = Omit<Zone, "id" | "canonAmount"> & { canonAmount?: number | null };

export interface NewClosure {
  from: string;
  to?: string;
  reason: string;
  confirm: boolean;
}

/** Códigos de error de la API (ProblemDetails › `code`). */
export const ARREARS_CODE = "reservas-bloqueadas-por-mora";
export const AFFECTED_CODE = "reservas-afectadas";

/** El estado de la API con las palabras del prototipo (`textoEstadoReserva`). */
export const A_ESTADO: Record<BookingStatus, EstadoReserva> = {
  confirmed: "confirmada",
  pending: "pendiente",
  rejected: "rechazada",
  cancelled: "cancelada",
};

/** Clave del ícono de la zona (`iconoDeZona`) a partir del nombre: salón, BBQ y cancha tienen el suyo. */
export function claveZona(nombre: string): string {
  const n = nombre.toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "");
  return n.includes("salon")
    ? "salon"
    : n.includes("bbq")
      ? "bbq"
      : n.includes("cancha")
        ? "cancha"
        : n;
}
