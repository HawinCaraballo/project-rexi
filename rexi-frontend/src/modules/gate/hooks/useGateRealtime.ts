"use client";

import { useEffect, useEffectEvent, useState } from "react";
import type { HubConnection } from "@microsoft/signalr";
import { API_URL } from "@/lib/constants";
import { currentToken } from "@/services/api";

const REINTENTO = 30_000;

/**
 * Tiempo real de portería. El servidor solo avisa «los avisos cambiaron»; `onChange` vuelve a pedir la lista.
 * Mientras conecta es `null`; `false` si no hay conexión: ahí la pantalla sigue con la consulta periódica.
 */
export function useGateRealtime(enabled: boolean, onChange: () => void): boolean | null {
  const [enVivo, setEnVivo] = useState<boolean | null>(null);
  const cambio = useEffectEvent(onChange);

  useEffect(() => {
    if (!enabled) return;
    let activo = true;
    let hub: HubConnection | undefined;
    let espera: ReturnType<typeof setTimeout> | undefined;

    async function conectar() {
      try {
        await hub!.start();
        if (!activo) return;
        setEnVivo(true);
        // Lo que pasó mientras no había conexión.
        cambio();
      } catch {
        if (!activo) return;
        setEnVivo(false);
        espera = setTimeout(() => void conectar(), REINTENTO);
      }
    }

    // Se carga aparte: solo portería la usa.
    void import("@microsoft/signalr").then(({ HttpTransportType, HubConnectionBuilder, LogLevel }) => {
      if (!activo) return;
      hub = new HubConnectionBuilder()
        // «Long polling»: pasa por el reenvío /api/v1 y el token viaja en la cabecera, no en la dirección.
        .withUrl(`${API_URL}/hubs/gate`, { transport: HttpTransportType.LongPolling, accessTokenFactory: currentToken })
        .withAutomaticReconnect({ nextRetryDelayInMilliseconds: (r) => Math.min(REINTENTO, 1000 * 2 ** r.previousRetryCount) })
        .configureLogging(LogLevel.None)
        .build();
      hub.on("alertsChanged", () => cambio());
      hub.onreconnecting(() => activo && setEnVivo(false));
      hub.onreconnected(() => {
        if (!activo) return;
        setEnVivo(true);
        cambio();
      });
      hub.onclose(() => {
        if (!activo) return;
        setEnVivo(false);
        espera = setTimeout(() => void conectar(), REINTENTO);
      });
      void conectar();
    });

    return () => {
      activo = false;
      clearTimeout(espera);
      setEnVivo(null);
      void hub?.stop();
    };
  }, [enabled]);

  return enVivo;
}
