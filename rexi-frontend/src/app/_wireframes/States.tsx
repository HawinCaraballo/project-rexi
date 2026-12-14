import { Link } from "@/i18n/navigation";
import { cx } from "@/lib/format";

export type Estado = "normal" | "cargando" | "vacio" | "error";

export type SearchParams = Promise<Record<string, string | string[] | undefined>>;

export function param(p: Record<string, string | string[] | undefined>, key: string): string | undefined {
  const v = p[key];
  return Array.isArray(v) ? v[0] : v;
}

export function estadoDe(p: Record<string, string | string[] | undefined>): Estado {
  const e = param(p, "estado");
  return e === "cargando" || e === "vacio" || e === "error" ? e : "normal";
}

/**
 * Barra del prototipo (no es parte del producto): muestra cada estado de la pantalla.
 * Va punteada para que no se confunda con la interfaz.
 */
export function StateBar({
  path,
  current,
  options,
  extra = {},
  name = "estado",
  label = "Wireframe",
}: {
  path: string;
  current: string;
  options: { value: string; label: string }[];
  extra?: Record<string, string>;
  /** Parámetro de la URL que cambia esta barra. */
  name?: string;
  label?: string;
}) {
  return (
    <nav data-wireframe aria-label={`${label} (prototipo)`} className="border-b-2 border-dashed border-border-control bg-canvas">
      <div className="mx-auto flex max-w-content flex-wrap items-center gap-x-2 gap-y-1 px-page py-2">
        <span className="type-caption text-text-tertiary">{label}</span>
        {options.map((o) => {
          const q = new URLSearchParams({ ...extra, ...(o.value === "normal" ? {} : { [name]: o.value }) }).toString();
          const on = o.value === current;
          return (
            <Link
              key={o.value}
              href={q ? `${path}?${q}` : path}
              aria-current={on ? "true" : undefined}
              className={cx("inline-flex min-h-target items-center rounded-md px-2 type-caption", on ? "font-medium text-text underline underline-offset-4" : "text-text-secondary hover:bg-surface-hover")}
            >
              {o.label}
            </Link>
          );
        })}
      </div>
    </nav>
  );
}

export const baseStates = [
  { value: "normal", label: "Con datos" },
  { value: "cargando", label: "Cargando" },
  { value: "vacio", label: "Vacío" },
  { value: "error", label: "Error" },
];

/** Estados de red (E2, E4, E5): se agregan a la barra solo donde aplican. */
export const sinConexion = { value: "sin-conexion", label: "Sin conexión" };
export const tiempoAgotado = { value: "tiempo-agotado", label: "Tiempo agotado" };
/** E1: la acción principal de la pantalla falla al ejecutarla. */
export const errorAccion = { value: "error-accion", label: "Error al ejecutar" };
/** Punto 8: lista larga inventada, para ver la paginación sin tocar los datos de la demo. */
export const muchos = { value: "muchos", label: "Muchos" };
