"use client";

import { PushPin } from "@phosphor-icons/react";
import { Tooltip } from "@/components/ui/Tooltip";
import { fechaCorta } from "@/lib/fechas";

/**
 * Chincheta del comunicado importante, con la explicación en el tooltip del sistema.
 * Peso regular en azul noche: el ámbar queda solo para advertencias.
 */
export function Fijo({ hasta }: { hasta: string }) {
  return (
    <Tooltip label="Importante" trigger={<PushPin size={16} aria-hidden />} triggerClassName="size-6 justify-center text-primary before:-inset-2.5">
      Importante, fijo hasta el {fechaCorta(hasta)}
    </Tooltip>
  );
}
