import { deTurno, PIN_TEMPORAL, usuarioDe, vigilantes, type EstadoVigilante } from "@/app/[locale]/administradora/porteria/datos";
import type { NewStaff, StaffAccess, StaffSecret, StaffState, StaffUser } from "../types";

/** Contraseña temporal de ejemplo (inventada). */
const CLAVE_TEMPORAL = "k7mp-3xtr-9wqa";

const estados: Record<EstadoVigilante, StaffState> = { activo: "active", pin_temporal: "pending", bloqueado: "locked", dado_de_baja: "deactivated" };

const admin = (id: string, fullName: string, email: string, state: StaffState, isMe = false): StaffUser => ({
  id, fullName, email, role: "admin", state, username: null, document: null, phone: null, securityCompany: null, isMe, onDuty: false,
});

/** Usuarios de la demo (sin API): los vigilantes del prototipo más la administración. Todo es inventado y vive en memoria. */
let usuarios: StaffUser[] = [
  admin("adm-1", "Carolina Ruiz", "carolina.ruiz@example.com", "active", true),
  admin("adm-2", "Marta Pérez Solano", "marta.perez@example.com", "pending"),
  ...vigilantes.map((v): StaffUser => ({
    id: v.id, fullName: v.nombre, email: `${v.usuario}@example.com`, role: "guard", state: estados[v.estado], username: v.usuario,
    document: v.documento, phone: v.celular, securityCompany: v.empresa, isMe: false, onDuty: v.id === deTurno.id,
  })),
];

const espera = <T,>(valor: () => T) => new Promise<T>((ok, no) => setTimeout(() => { try { ok(valor()); } catch (e) { no(e); } }, 600));
const campo = (key: string, mensaje: string) => ({ status: 422, title: "Revisa los campos marcados.", errors: { [key]: [mensaje] } });

function cambiar(id: string, datos: Partial<StaffUser>): StaffUser {
  usuarios = usuarios.map((u) => (u.id === id ? { ...u, ...datos } : u));
  return usuarios.find((u) => u.id === id)!;
}

export const staffDemo = {
  // Sin espera: `check:a11y` mediría el contraste a mitad de la animación de entrada de la tabla.
  list: () => Promise.resolve([...usuarios].sort((a, b) => a.fullName.localeCompare(b.fullName, "es"))),
  create: (_complexId: string, n: NewStaff) =>
    espera((): StaffAccess => {
      const correo = n.email.toLowerCase();
      const igual = usuarios.find((u) => u.email === correo);
      if (igual) throw campo("email", `Ya es usuario de este conjunto: ${igual.fullName}`);
      const base = usuarioDe(n.name);
      const libre = usuarios.some((u) => u.username === base) ? `${base}2` : base;
      const user: StaffUser = {
        id: `nuevo-${usuarios.length}`, fullName: n.name, email: correo, role: n.role, state: "pending", username: n.role === "guard" ? libre : null,
        document: n.document, phone: n.phone, securityCompany: n.securityCompany ?? null, isMe: false, onDuty: false,
      };
      usuarios = [...usuarios, user];
      return { user, temporaryPassword: CLAVE_TEMPORAL, temporaryPin: n.role === "guard" ? PIN_TEMPORAL : null };
    }),
  reset: (_complexId: string, id: string, secret: StaffSecret) =>
    espera((): StaffAccess => ({
      user: cambiar(id, { state: "pending", onDuty: false }),
      temporaryPassword: secret === "password" ? CLAVE_TEMPORAL : null,
      temporaryPin: secret === "pin" ? PIN_TEMPORAL : null,
    })),
  setActive: (_complexId: string, id: string, active: boolean) => espera(() => cambiar(id, { state: active ? "active" : "deactivated", onDuty: false })),
};
