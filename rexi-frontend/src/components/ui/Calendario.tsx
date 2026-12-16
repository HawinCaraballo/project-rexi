"use client";

import { useId } from "react";
import { hoy as hoyBogota } from "@/lib/fechas";
import { Button } from "./Button";
import { CabeceraMes, GrillaMes } from "./Fecha";

/**
 * Calendario fijo (CEO, 2026-12-14): el mes completo a la vista, en una tarjeta, para elegir un día y ver
 * cuántos registros tiene cada uno. Usa la misma grilla y el mismo teclado que el campo de fecha.
 * Se navega mes a mes dentro de `desde`–`hasta` (en reservas, el mes actual y 5 más) y «Hoy» vuelve al día de hoy.
 */
export function Calendario({
  mes,
  onMes,
  dia,
  onDia,
  marcas,
  textoMarca,
  desde,
  hasta,
  desactivado,
}: {
  /** «2026-12» */
  mes: string;
  onMes: (mes: string) => void;
  dia: string | null;
  onDia: (dia: string) => void;
  /** Días con algo: «2026-12-13» → 2. */
  marcas: Record<string, number>;
  /** «2 reservas». */
  textoMarca: (n: number) => string;
  /** Meses navegables. */
  desde: string;
  hasta: string;
  desactivado?: (dia: string) => boolean;
}) {
  const id = useId();
  const hoy = hoyBogota();
  const enHoy = mes === hoy.slice(0, 7) && dia === hoy;
  return (
    <div className="flex flex-col gap-3 rounded-lg bg-surface p-card">
      <CabeceraMes
        id={`${id}-mes`}
        grande
        mes={mes}
        onMes={onMes}
        desde={desde}
        hasta={hasta}
        extra={
          <Button
            variant="secondary"
            size="sm"
            disabled={enHoy}
            onClick={() => {
              onMes(hoy.slice(0, 7));
              onDia(hoy);
            }}
          >
            Hoy
          </Button>
        }
      />
      <GrillaMes mes={mes} onMes={(m) => m >= desde && m <= hasta && onMes(m)} tituloId={`${id}-mes`} elegido={dia} onElegir={onDia} min={`${desde}-01`} max={`${hasta}-31`} desactivado={desactivado} marcas={marcas} textoMarca={textoMarca} amplio />
      <p className="flex items-center gap-2 type-body-sm text-text-secondary">
        <span aria-hidden className="inline-flex min-w-6 items-center justify-center rounded-full bg-primary px-2 type-caption font-semibold text-on-primary">
          2
        </span>
        Cuántas hay ese día. Con el borde azul, hoy.
      </p>
    </div>
  );
}
