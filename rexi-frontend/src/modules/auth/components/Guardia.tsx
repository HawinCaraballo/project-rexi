"use client";

import { useEffect, type ReactNode } from "react";
import { usePathname, useRouter } from "@/i18n/navigation";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";
import { destinoGuardia, type SuperficieProtegida } from "../superficies";

/**
 * Protege una superficie según el rol, con datos reales. El token vive en memoria, así que la revisión es del lado
 * del cliente: mientras se recupera la sesión no se pinta nada. La API valida el rol de todos modos en cada endpoint.
 * Con datos de demostración no hace nada: el prototipo se recorre sin sesión.
 */
export function Guardia({ superficie, children }: { superficie: SuperficieProtegida; children: ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const { user, sessionChecked } = useAuthStore();
  const destino = USE_DEMO_DATA ? null : destinoGuardia(superficie, user?.role ?? null);
  const listo = USE_DEMO_DATA || Boolean(user) || sessionChecked;

  useEffect(() => {
    if (listo && destino && destino !== pathname) router.replace(destino);
  }, [listo, destino, pathname, router]);

  if (USE_DEMO_DATA) return children;
  if (!listo || destino)
    return (
      <div role="status" aria-busy="true" className="flex min-h-dvh items-center justify-center fondo-lienzo">
        <span className="sr-only">Cargando</span>
      </div>
    );
  return children;
}
