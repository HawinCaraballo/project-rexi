import { createNavigation } from "next-intl/navigation";
import { routing } from "./routing";

/** Usa estos en vez de next/link y next/navigation: conservan el idioma en cada enlace. */
export const { Link, redirect, usePathname, useRouter, getPathname } = createNavigation(routing);
