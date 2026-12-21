"use client";

import { useTranslations } from "next-intl";
import { Estado, type Tono } from "@/components/ui/Estado";
import type { TaskState, TicketStatus } from "./types";

const tonosTicket: Record<TicketStatus, Tono> = { new: "espera", assigned: "espera", inProgress: "espera", resolved: "bien", closed: "cerrado" };
const tonosTarea: Record<TaskState, Tono> = { active: "bien", paused: "espera", retired: "cerrado" };

/** Estados siempre en chip (regla global de specs.md). */
export function EstadoTicket({ status }: { status: TicketStatus }) {
  const t = useTranslations("mantenimiento.status");
  return <Estado tono={tonosTicket[status]}>{t(status)}</Estado>;
}

export function EstadoTarea({ state }: { state: TaskState }) {
  const t = useTranslations("mantenimiento.taskState");
  return <Estado tono={tonosTarea[state]}>{t(state)}</Estado>;
}

export function EstadoProveedor({ active }: { active: boolean }) {
  const t = useTranslations("mantenimiento.providerState");
  return <Estado tono={active ? "bien" : "cerrado"}>{t(active ? "active" : "inactive")}</Estado>;
}
