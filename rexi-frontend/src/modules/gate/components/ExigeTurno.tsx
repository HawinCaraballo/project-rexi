"use client";

import { useEffect } from "react";
import { useRouter } from "@/i18n/navigation";
import { useShift } from "../hooks/useShift";

/**
 * Portería se opera con un turno abierto: sin él, lleva a recibirlo. No espera ni bloquea: si la consulta falla,
 * la caseta sigue atendiendo (*Supuesto*: la API tampoco exige turno para registrar una entrada).
 */
export function ExigeTurno() {
  const router = useRouter();
  const { data } = useShift();
  const falta = data?.current === null;
  useEffect(() => {
    if (falta) router.replace("/porteria/ingreso");
  }, [falta, router]);
  return null;
}
