"use client";

import { Plus } from "@phosphor-icons/react";
import { useTranslations } from "next-intl";
import { PageTitle } from "@/app/_wireframes/Shell";
import { ButtonLink } from "@/components/ui/ButtonLink";

export function EncabezadoUsuarios() {
  const t = useTranslations("usuarios");
  return <PageTitle title={t("title")} description={t("description")} aside={<ButtonLink href="/administradora/usuarios/nuevo" icon={Plus}>{t("new")}</ButtonLink>} />;
}
