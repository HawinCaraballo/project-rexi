"use client";

import { useEffect } from "react";
import { usePathname, useRouter } from "@/i18n/navigation";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";
import { rutaIngreso } from "../superficies";

/**
 * Pantallas con datos reales: sin sesión, lleva a ingresar. Devuelve true cuando ya se puede pedir datos.
 * Con datos de demostración siempre es true (el prototipo no pide sesión).
 */
export function useRequireSession(): boolean {
  const router = useRouter();
  const pathname = usePathname();
  const { isAuthenticated, sessionChecked } = useAuthStore();
  useEffect(() => {
    if (!USE_DEMO_DATA && sessionChecked && !isAuthenticated) router.replace(rutaIngreso(pathname.startsWith("/porteria")));
  }, [isAuthenticated, sessionChecked, router, pathname]);
  return USE_DEMO_DATA || isAuthenticated;
}
