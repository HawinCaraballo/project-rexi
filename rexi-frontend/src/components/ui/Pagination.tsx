"use client";

import { CaretLeft, CaretRight } from "@phosphor-icons/react";
import { Button } from "./Button";

/**
 * Paginación para tablas que crecen. Va debajo de la tabla, fuera de su caja.
 * Dice qué filas se ven y cuántas hay; dos botones de 44 px para moverse.
 */
export function Pagination({ page, pageSize, total, onChange, label = "Páginas" }: { page: number; pageSize: number; total: number; onChange: (page: number) => void; label?: string }) {
  const pages = Math.max(1, Math.ceil(total / pageSize));
  if (total <= pageSize) return null;
  const desde = (page - 1) * pageSize + 1;
  const hasta = Math.min(total, page * pageSize);
  return (
    <nav aria-label={label} className="flex items-center justify-between gap-4">
      <p className="type-body-sm text-text-secondary tabular-nums" aria-live="polite">
        {desde} a {hasta} de {total}
      </p>
      <div className="flex gap-2">
        <Button variant="secondary" iconOnly icon={CaretLeft} label="Página anterior" disabled={page <= 1} onClick={() => onChange(page - 1)} />
        <Button variant="secondary" iconOnly icon={CaretRight} label="Página siguiente" disabled={page >= pages} onClick={() => onChange(page + 1)} />
      </div>
    </nav>
  );
}

/** Corta las filas de la página actual. */
export function pagina<T>(rows: T[], page: number, pageSize: number): T[] {
  return rows.slice((page - 1) * pageSize, page * pageSize);
}
