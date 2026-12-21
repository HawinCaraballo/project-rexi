"use client";

import { useTranslations } from "next-intl";
import { Estado, type Tono } from "@/components/ui/Estado";
import type { ExpenseStatus } from "./types";

const tonos: Record<ExpenseStatus, Tono> = { active: "bien", voided: "cerrado" };

/** Estado de un gasto siempre en chip (regla global de specs.md). */
export function EstadoGasto({ status }: { status: ExpenseStatus }) {
  const t = useTranslations("gastos.status");
  return <Estado tono={tonos[status]}>{t(status)}</Estado>;
}
