"use client";

import { useTranslations } from "next-intl";
import { Estado, type Tono } from "@/components/ui/Estado";
import type { FineStatus } from "./types";

const tonos: Record<FineStatus, Tono> = {
  pendingApproval: "espera",
  approved: "espera",
  inAppeal: "espera",
  final: "problema",
  charged: "cerrado",
  rejected: "cerrado",
  dismissed: "cerrado",
  annulled: "cerrado",
};

/** Estado de una multa siempre en chip (regla global de specs.md). */
export function EstadoMulta({ status }: { status: FineStatus }) {
  const t = useTranslations("multas.status");
  return <Estado tono={tonos[status]}>{t(status)}</Estado>;
}
