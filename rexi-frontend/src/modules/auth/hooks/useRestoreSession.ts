"use client";

import { useEffect } from "react";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";
import { refreshSession } from "@/services/api";

/**
 * Al abrir la app, recupera la sesión con la cookie de refresco: el token de acceso vive solo en memoria
 * y se pierde al recargar. Sin backend (demo) no hace nada.
 */
export function useRestoreSession() {
  useEffect(() => {
    if (USE_DEMO_DATA || useAuthStore.getState().isAuthenticated) return;
    void refreshSession().finally(() => useAuthStore.getState().setSessionChecked());
  }, []);
}
