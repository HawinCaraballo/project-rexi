import type { Icon } from "@phosphor-icons/react";
import { CheckCircle, Clock, MinusCircle, WarningCircle } from "@phosphor-icons/react/ssr";
import { cx } from "@/lib/format";

/**
 * Estado con color e ícono (aprobado por el CEO el 2026-12-12; reemplaza la regla «estado normal = texto»).
 * Cuatro tonos y nada más: el color nunca va solo, siempre con ícono y texto.
 *  - bien (verde): ya quedó, no pide nada.
 *  - espera (ámbar): en curso o por revisar.
 *  - problema (rojo): vencido, rechazado o en mora.
 *  - cerrado (neutro): cancelado, retirado o terminado sin problema.
 */
export type Tono = "bien" | "espera" | "problema" | "cerrado";

const estilos: Record<Tono, { clase: string; icono: Icon }> = {
  bien: { clase: "bg-secondary-tint text-on-secondary-tint", icono: CheckCircle },
  espera: { clase: "bg-tertiary-tint text-on-tertiary-tint", icono: Clock },
  problema: { clase: "bg-danger-tint text-on-danger-tint", icono: WarningCircle },
  cerrado: { clase: "bg-surface-subtle text-text-secondary", icono: MinusCircle },
};

// Por raíz de la palabra, para cubrir masculino, femenino y plural.
const raices: [string, Tono][] = [
  ["en mora", "problema"], ["rechazad", "problema"], ["vencid", "problema"], ["bloquead", "problema"],
  ["tiempo agotado", "problema"], ["fuera de horario", "problema"], ["enlace vencido", "problema"], ["error", "problema"], ["no existe", "problema"],
  ["por ", "espera"], ["pendiente", "espera"], ["en validación", "espera"], ["en revisión", "espera"],
  ["en trámite", "espera"], ["aún no vigente", "espera"], ["invitad", "espera"], ["invitación", "espera"], ["radicad", "espera"],
  ["recibid", "espera"], ["respondid", "espera"], ["borrador", "espera"], ["solicitad", "espera"], ["programad", "espera"],
  ["cancelad", "cerrado"], ["dado de baja", "cerrado"], ["dada de baja", "cerrado"], ["retirad", "cerrado"],
  ["anulad", "cerrado"], ["revocad", "cerrado"], ["inactiv", "cerrado"], ["expirad", "cerrado"], ["salió", "cerrado"],
  ["cerrad", "cerrado"], ["desactivad", "cerrado"], ["sin cuenta", "cerrado"],
  ["aprobad", "bien"], ["aplicad", "bien"], ["pagad", "bien"], ["vigente", "bien"], ["confirmad", "bien"],
  ["activ", "bien"], ["validad", "bien"], ["publicad", "bien"], ["al día", "bien"], ["adentro", "bien"],
  ["entregad", "bien"], ["a tiempo", "bien"], ["en el conjunto", "bien"], ["habilitad", "bien"], ["abiert", "bien"], ["autorizad", "bien"],
];

/** Tono según el texto del estado; `undefined` si no es un estado conocido (se queda como texto). */
export function tonoDeEstado(texto: string): Tono | undefined {
  const t = texto.toLowerCase();
  return raices.find(([r]) => t.startsWith(r))?.[1];
}

export function Estado({ children, tono }: { children: string; tono?: Tono }) {
  const t = tono ?? tonoDeEstado(children);
  // `data-estado-sin-tono` deja encontrar los estados que faltan en `raices` (barrido del punto 3).
  if (!t) return <span data-estado-sin-tono className="type-body-sm text-text-secondary">{children}</span>;
  const { clase, icono: Ic } = estilos[t];
  return (
    // `data-estado`: en la columna de estado de una tabla, todos los chips se estiran al ancho del más largo.
    <span data-estado className={cx("inline-flex items-center gap-1 rounded-sm px-2 py-1 type-status", clase)}>
      <Ic size={16} weight="bold" aria-hidden className="shrink-0" />
      {children}
    </span>
  );
}
