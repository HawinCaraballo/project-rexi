"use client";

import { Status, type PaymentStatus } from "./Status";
import { Tooltip } from "./Tooltip";

/** Diccionario único de estados de pago: qué significa y qué hacer. Para la administradora. */
export const statusHelp: Record<PaymentStatus, string> = {
  pagado: "La unidad no debe nada a la fecha.",
  pendiente: "Tiene una cuota del mes sin pagar y aún no vence.",
  "en-validacion": "Subió un comprobante. Mientras se valida, los bloqueos por mora quedan suspendidos.",
  "en-mora": "Tiene cuotas vencidas. Genera interés simple y puede activar bloqueos según las reglas del conjunto.",
};

/** El mismo diccionario, dicho al residente. */
export const statusHelpResidente: Record<PaymentStatus, string> = {
  pagado: "Estás al día.",
  pendiente: "Tienes una cuota del mes por pagar y aún no vence.",
  "en-validacion": "Subiste un comprobante. Mientras la administración lo valida, los bloqueos por mora quedan suspendidos.",
  "en-mora": "Tienes cuotas vencidas. Generan interés simple y pueden bloquear reservas según las reglas del conjunto.",
};

/**
 * Estado de pago con explicación. Se abre al pasar el mouse, al enfocar o al tocar; Esc lo cierra.
 * Los estados normales (pagado, pendiente) quedan como texto; solo los que piden acción llevan color.
 */
export function StatusTip({ value, align = "start", audience = "administradora" }: { value: PaymentStatus; align?: "start" | "end"; audience?: "administradora" | "residente" }) {
  return (
    <Tooltip
      align={align}
      trigger={<Status value={value} />}
      triggerClassName="min-h-6 before:-inset-x-1 before:-inset-y-2.5 hover:underline hover:decoration-dotted hover:underline-offset-4"
    >
      {(audience === "residente" ? statusHelpResidente : statusHelp)[value]}
    </Tooltip>
  );
}
