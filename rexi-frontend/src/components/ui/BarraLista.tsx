import type { ReactNode } from "react";
import { cx } from "@/lib/format";

/**
 * Barra sobre una lista (CEO, 2026-12-14): lo de la izquierda (buscador, aviso, «elegir todos») y «Filtrar»
 * a la derecha, en la misma línea desde tablet. En celular se apilan y «Filtrar» queda de último.
 * `alinear="centro"` cuando lo de la izquierda no es un campo con etiqueta (un aviso, una casilla).
 */
export function BarraLista({ children, filtro, alinear = "abajo" }: { children?: ReactNode; filtro: ReactNode; alinear?: "abajo" | "centro" }) {
  return (
    <div className={cx("flex flex-col gap-3 tablet:flex-row", alinear === "abajo" ? "tablet:items-end" : "tablet:items-center")}>
      <div className="min-w-0 flex-1">{children}</div>
      <div className="flex shrink-0 justify-end">{filtro}</div>
    </div>
  );
}
