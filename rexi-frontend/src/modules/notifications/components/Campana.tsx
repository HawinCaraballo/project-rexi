"use client";

import { Bell } from "@phosphor-icons/react";
import { useTranslations } from "next-intl";
import { Link } from "@/i18n/navigation";
import { useUnreadCount } from "../hooks/useNotifications";

/** Campana de la cabecera: lleva a la bandeja y dice cuántas hay sin leer (el número también se anuncia a lectores de pantalla). */
export function Campana({ href }: { href: string }) {
  const t = useTranslations("notificaciones");
  const { data } = useUnreadCount();
  const sin = data ?? 0;
  return (
    <Link href={href} className="relative inline-flex size-target items-center justify-center rounded-md hover:bg-surface-hover">
      <Bell size={24} aria-hidden />
      {sin > 0 && (
        <span aria-hidden className="absolute top-1 right-1 inline-flex min-w-5 items-center justify-center rounded-full bg-danger px-1 type-caption font-semibold text-on-primary tabular-nums">
          {sin > 99 ? "99+" : sin}
        </span>
      )}
      <span className="sr-only">{sin > 0 ? t("bellUnread", { count: sin }) : t("bell")}</span>
    </Link>
  );
}
