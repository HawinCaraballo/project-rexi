"use client";

import { useEffect } from "react";
import { useRouter } from "@/i18n/navigation";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";

/**
 * Pantallas con datos reales: sin sesión, lleva a ingresar. Devuelve true cuando ya se puede pedir datos.
 * Con datos de demostración siempre es true (el prototipo no pide sesión).
 */
export function useRequireSession(): boolean {
  const router = useRouter();
  const { isAuthenticated, sessionChecked } = useAuthStore();
  useEffect(() => {
    if (!USE_DEMO_DATA && sessionChecked && !isAuthenticated) router.replace("/residente/ingresar");
  }, [isAuthenticated, sessionChecked, router]);
  return USE_DEMO_DATA || isAuthenticated;
}
