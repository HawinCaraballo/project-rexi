"use client";

import { Globe } from "@phosphor-icons/react";
import { useLocale, useTranslations } from "next-intl";
import { Link, usePathname } from "@/i18n/navigation";
import { routing, type Locale } from "@/i18n/routing";
import { cx } from "@/lib/format";

/**
 * Cambia entre español e inglés en la misma pantalla.
 * Muestra el nombre del otro idioma en su propio idioma («English», «Español»).
 */
export function Idioma({ oscuro }: { oscuro?: boolean }) {
  const actual = useLocale() as Locale;
  const t = useTranslations("language");
  const pathname = usePathname();
  const otro = routing.locales.find((l) => l !== actual) ?? routing.defaultLocale;
  return (
    <Link
      href={pathname}
      locale={otro}
      hrefLang={otro}
      className={cx(
        "inline-flex min-h-target items-center gap-2 rounded-md px-3 type-label",
        oscuro ? "text-on-primary/80 hover:bg-white/10 hover:text-on-primary" : "text-text-secondary hover:bg-surface-hover hover:text-text",
      )}
    >
      <Globe size={20} aria-hidden />
      <span className="sr-only">{t("label")}: </span>
      <span lang={otro}>{t(otro)}</span>
    </Link>
  );
}
