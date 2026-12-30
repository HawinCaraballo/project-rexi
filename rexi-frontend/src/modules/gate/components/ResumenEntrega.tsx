"use client";

import { useTranslations } from "next-intl";
import { Datum } from "@/app/_wireframes/Shell";
import type { GateHandover } from "../types";

/** Cómo queda la portería (B0 al recibir y B4 al cerrar). */
export function ResumenEntrega({ datos }: { datos: GateHandover }) {
  const t = useTranslations("turnos");
  return (
    <>
      <dl className="grid grid-cols-2 items-end gap-6 tablet:grid-cols-3">
        <Datum label={t("inside")} strong numeric>{datos.visitorsInside}</Datum>
        <Datum label={t("overdue")} strong numeric>{datos.visitsOverdue}</Datum>
        <Datum label={t("parcels")} strong numeric>{datos.parcelsPending}</Datum>
      </dl>
      {datos.visitsOverdue > 0 && <p className="type-body-sm text-text-secondary">{t("overdueNote")}</p>}
    </>
  );
}
