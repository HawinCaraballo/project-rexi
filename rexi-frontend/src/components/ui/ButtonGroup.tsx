import type { ReactNode } from "react";

/**
 * Grupo de botones hermanos. Un solo lugar para el orden y el espaciado de las acciones:
 * - En celular, apiladas y a todo el ancho; desde tablet, en fila.
 * - La acción principal va primero en el código: arriba en celular y a la izquierda desde tablet.
 * - `align="end"`: la fila se pega a la derecha (pie de formularios y tarjetas).
 * - Desde tablet el grupo no se encoge: una nota larga al lado se acomoda, los botones no.
 * - `stretch`: en celular cada botón ocupa todo el ancho, aunque no tenga `block`.
 */
export function ButtonGroup({
  align = "start",
  stretch = false,
  className = "",
  children,
}: {
  align?: "start" | "end";
  stretch?: boolean;
  className?: string;
  children: ReactNode;
}) {
  const clases = [
    "flex flex-col gap-2 tablet:shrink-0 tablet:flex-row tablet:gap-4",
    align === "end" ? "tablet:justify-end" : "",
    stretch ? "[&>*]:w-full tablet:[&>*]:w-auto" : "",
    className,
  ]
    .filter(Boolean)
    .join(" ");
  return <div className={clases}>{children}</div>;
}
