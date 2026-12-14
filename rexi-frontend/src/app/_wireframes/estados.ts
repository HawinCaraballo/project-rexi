import type { EstadoCuenta } from "@/data";
import type { PaymentStatus } from "@/components/ui/Status";

/** Estado de cuenta de los datos → estado visible (Status y StatusTip). */
export const aStatus: Record<EstadoCuenta, PaymentStatus> = {
  pagado: "pagado",
  pendiente: "pendiente",
  pago_en_validacion: "en-validacion",
  en_mora: "en-mora",
};
