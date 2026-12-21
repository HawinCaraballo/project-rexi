"use client";

import { useTranslations } from "next-intl";
import { Estado, type Tono } from "@/components/ui/Estado";
import type { IncidentPriority, IncidentStatus } from "./types";

const tonosEstado: Record<IncidentStatus, Tono> = { new: "espera", inReview: "espera", attended: "bien", discarded: "cerrado" };
const tonosPrioridad: Record<IncidentPriority, Tono> = { urgent: "problema", high: "problema", medium: "espera", low: "cerrado", unclassified: "cerrado" };

/** Estados siempre en chip (regla global de specs.md). */
export function EstadoNovedad({ status }: { status: IncidentStatus }) {
  const t = useTranslations("novedades.status");
  return <Estado tono={tonosEstado[status]}>{t(status)}</Estado>;
}

export function PrioridadNovedad({ priority }: { priority: IncidentPriority }) {
  const t = useTranslations("novedades.priority");
  return <Estado tono={tonosPrioridad[priority]}>{t(priority)}</Estado>;
}
