"use client";

import { useTranslations } from "next-intl";
import type { StaffAccess } from "../types";

function Dato({ label, children, clave }: { label: string; children: string; clave?: boolean }) {
  return (
    <div className="flex min-w-0 flex-col gap-1">
      <dt className="type-caption text-text-secondary">{label}</dt>
      <dd className={clave ? "type-title-2 tabular-nums" : "type-title-3 break-words"}>{children}</dd>
    </div>
  );
}

/** Con qué ingresa la persona. Los datos temporales se ven solo aquí: después se restablecen. */
export function DatosAcceso({ acceso }: { acceso: StaffAccess }) {
  const t = useTranslations("usuarios.access");
  const { user, temporaryPassword, temporaryPin } = acceso;
  if (!temporaryPassword && !temporaryPin) return <p className="type-body">{t("existing", { email: user.email })}</p>;
  return (
    <div className="flex flex-col gap-6">
      {temporaryPassword && (
        <dl aria-label={t("withEmail")} className="grid gap-4 tablet:grid-cols-2">
          <Dato label={t("email")}>{user.email}</Dato>
          <Dato label={t("password")} clave>{temporaryPassword}</Dato>
        </dl>
      )}
      {temporaryPin && (
        <dl aria-label={t("withPin")} className="grid gap-4 tablet:grid-cols-2">
          <Dato label={t("username")}>{user.username ?? ""}</Dato>
          <Dato label={t("pin")} clave>{temporaryPin}</Dato>
        </dl>
      )}
      <div className="flex flex-col gap-1">
        <p className="type-body">{temporaryPassword && temporaryPin ? t("deliverBoth") : t("deliver")}</p>
        <p className="type-body-sm text-text-secondary">{t("warning")}</p>
      </div>
    </div>
  );
}
