/** Usuarios de administración y portería (rexi-backend › Rexi.Application/Staff). */
export type StaffRole = "admin" | "guard";
export type StaffState = "active" | "pending" | "locked" | "deactivated";
export type StaffSecret = "password" | "pin";

export interface StaffUser {
  id: string;
  fullName: string;
  email: string;
  role: StaffRole;
  state: StaffState;
  /** Usuario de la caseta, para ingresar con PIN. Solo portería. */
  username: string | null;
  document: string | null;
  phone: string | null;
  securityCompany: string | null;
  isMe: boolean;
  /** Tiene un turno abierto en portería. */
  onDuty: boolean;
}

/** Los datos temporales vienen una sola vez. Sin ninguno, la persona ya tenía cuenta y entra con la suya. */
export interface StaffAccess {
  user: StaffUser;
  temporaryPassword: string | null;
  temporaryPin: string | null;
}

export interface NewStaff {
  role: StaffRole;
  name: string;
  document: string;
  phone: string;
  email: string;
  securityCompany?: string;
  dataAuthorized: boolean;
}
