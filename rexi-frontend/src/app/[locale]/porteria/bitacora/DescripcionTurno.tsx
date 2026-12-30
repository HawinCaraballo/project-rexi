"use client";

import { useTranslations } from "next-intl";
import { USE_DEMO_DATA } from "@/lib/constants";
import { horaCorta } from "@/lib/fechas";
import { useShift } from "@/modules/gate/hooks/useShift";
import { useAuthStore } from "@/store/authStore";
import { deTurno } from "../../administradora/porteria/datos";

/** De quién es el turno y desde cuándo. */
export function DescripcionTurno() {
  const t = useTranslations("turnos");
  const user = useAuthStore((s) => s.user);
  const { data } = useShift();
  const nombre = (USE_DEMO_DATA ? deTurno.nombre : (user?.fullName ?? "")).split(" ").slice(0, 2).join(" ");
  const desde = USE_DEMO_DATA ? "6:00" : data?.current ? horaCorta(data.current.openedAt) : null;
  return <>{nombre && desde ? t("logSince", { name: nombre, time: desde }) : t("log")}</>;
}
