"use client";

import { useTranslations } from "next-intl";
import { Estado, type Tono } from "@/components/ui/Estado";
import type { SurveyStatus } from "./types";

const tonos: Record<SurveyStatus, Tono> = { open: "bien", closed: "cerrado", cancelled: "cerrado" };

/** Estado de una encuesta siempre en chip (regla global de specs.md). */
export function EstadoEncuesta({ status }: { status: SurveyStatus }) {
  const t = useTranslations("encuestas.status");
  return <Estado tono={tonos[status]}>{t(status)}</Estado>;
}
