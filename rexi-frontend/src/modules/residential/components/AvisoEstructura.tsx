"use client";

import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { formatPct } from "@/lib/format";
import { useAuthStore } from "@/store/authStore";
import { useActiveComplexId, useStructure } from "../hooks/useResidential";

/**
 * Aviso fijo del panel (A9) con datos reales: se queda mientras falte algo de la estructura para generar cuotas.
 * Uno solo a la vez, el que más bloquea primero.
 */
export function AvisoEstructura() {
  const sesion = useAuthStore((s) => s.isAuthenticated);
  const { id } = useActiveComplexId();
  const { data: s } = useStructure(sesion ? id : null, undefined, 1, 1);
  if (!s) return null;

  const fija = s.complex.feeMethod === "fixed";
  const aviso =
    s.status === "empty"
      ? { texto: "Faltan las torres y unidades.", href: "/administradora/estructura/importar", accion: "Importar" }
      : s.warnings.feeValueMissing
        ? { texto: fija ? "Falta el valor de la cuota mensual." : "Falta el presupuesto anual.", href: "/administradora/conjuntos/datos", accion: "Completar" }
        : s.warnings.coefficientsUnbalanced
          ? { texto: `Los coeficientes suman ${formatPct(s.coefficientSum)}.`, href: "/administradora/estructura", accion: "Revisar" }
          : null;
  if (!aviso) return null;

  return (
    <Banner
      tone="warning"
      action={
        <ButtonLink href={aviso.href} size="sm" variant="secondary">
          {aviso.accion}
        </ButtonLink>
      }
    >
      <span className="font-medium">Estructura incompleta:</span> {aviso.texto} Sin eso no se pueden generar cuotas.
    </Banner>
  );
}
