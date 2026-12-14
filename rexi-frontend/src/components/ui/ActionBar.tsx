"use client";

import type { ReactNode } from "react";
import { ButtonGroup } from "./ButtonGroup";

/**
 * Barra de acciones. Pasa la acción principal PRIMERO: así el orden de foco coincide con el visual.
 * Celular: fija abajo, a todo el ancho, con el área segura; la principal queda arriba. Reserva su espacio
 * para no tapar el último contenido.
 * Tablet y escritorio: al final del contenido, a la derecha, con la principal primera a la izquierda del grupo
 * (orden de Fluent): así el tab avanza de izquierda a derecha igual que la vista.
 * `pendientes`: campos con error por corregir. La nota pasa a ser un enlace que lleva al primero.
 */
export function ActionBar({ children, note, pendientes }: { children: ReactNode; note?: ReactNode; pendientes?: number }) {
  // El primer control con error: un campo, o la primera opción de un grupo con error.
  const irAlPrimero = () =>
    document
      .querySelector<HTMLElement>('input[aria-invalid="true"], select[aria-invalid="true"], textarea[aria-invalid="true"], fieldset[aria-invalid="true"] input:not(:disabled)')
      ?.focus();
  return (
    <>
      <div className="fixed inset-x-0 bottom-(--bottom-nav,0px) z-(--z-sticky) flex flex-col gap-2 bg-surface px-page pt-4 pb-[max(16px,env(safe-area-inset-bottom))] shadow-floating tablet:static tablet:flex-row tablet:items-center tablet:gap-4 tablet:bg-transparent tablet:p-0 tablet:shadow-none">
        {pendientes ? (
          <button type="button" onClick={irAlPrimero} className="self-start rounded-sm type-body-sm font-medium text-danger underline underline-offset-4 tablet:mr-auto tablet:self-auto">
            {pendientes === 1 ? "1 campo por corregir" : `${pendientes} campos por corregir`}
          </button>
        ) : (
          note && <div className="type-body-sm text-text-secondary tablet:mr-auto">{note}</div>
        )}
        <ButtonGroup stretch className="tablet:ml-auto">{children}</ButtonGroup>
      </div>
      <div aria-hidden className="h-40 tablet:hidden" />
    </>
  );
}
