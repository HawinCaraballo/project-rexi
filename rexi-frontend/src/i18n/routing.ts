import { defineRouting } from "next-intl/routing";

/**
 * Español (Colombia) es el idioma por defecto y va sin prefijo: /administradora.
 * Inglés va con prefijo: /en/administradora.
 */
export const routing = defineRouting({
  locales: ["es", "en"],
  defaultLocale: "es",
  localePrefix: "as-needed",
  // Sin prefijo siempre es español, aunque el navegador esté en inglés: el cambio de idioma es explícito.
  localeDetection: false,
});

export type Locale = (typeof routing.locales)[number];
