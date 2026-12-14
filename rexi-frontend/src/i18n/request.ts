import { hasLocale } from "next-intl";
import { getRequestConfig } from "next-intl/server";
import { locale as rootLocale } from "next/root-params";
import { routing } from "./routing";

/**
 * El idioma sale del segmento raíz `[locale]` con `next/root-params`: cualquier componente del
 * servidor lo lee sin que cada página llame a `setRequestLocale`, y las páginas siguen siendo estáticas.
 */
export default getRequestConfig(async ({ requestLocale }) => {
  let requested: string | undefined;
  try {
    requested = await rootLocale();
  } catch {
    requested = await requestLocale;
  }
  const locale = hasLocale(routing.locales, requested) ? requested : routing.defaultLocale;
  return {
    locale,
    timeZone: "America/Bogota",
    messages: (await import(`./messages/${locale}.json`)).default,
  };
});
