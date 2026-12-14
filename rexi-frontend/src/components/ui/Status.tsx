import { Estado } from "./Estado";

export type PaymentStatus = "pagado" | "en-validacion" | "en-mora" | "pendiente";

const labels: Record<PaymentStatus, string> = {
  pagado: "Pagado",
  "en-validacion": "En validación",
  "en-mora": "En mora",
  pendiente: "Pendiente",
};

/** Estado de pago: usa el mismo chip con color e ícono que el resto del producto. */
export function Status({ value }: { value: PaymentStatus }) {
  return <Estado>{labels[value]}</Estado>;
}

/**
 * Estado de otros módulos (plazos de PQRS, respuestas). «error» fuerza rojo y «aviso» ámbar;
 * sin tono, el color sale del texto (`tonoDeEstado`).
 */
export function Tag({ tone, children }: { tone?: "error" | "aviso"; children: React.ReactNode }) {
  // «Vencida hace {duración}» llega en partes: se une en un solo texto para que también lleve chip.
  const texto = Array.isArray(children) && children.every((c) => typeof c === "string" || typeof c === "number") ? children.join("") : children;
  if (typeof texto !== "string") return <>{children}</>;
  return <Estado tono={tone === "error" ? "problema" : tone === "aviso" ? "espera" : undefined}>{texto}</Estado>;
}
