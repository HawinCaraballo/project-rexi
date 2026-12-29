"use client";

import { Pagination, pagina } from "./Pagination";
import { useEffect, useRef, useState, type MouseEvent, type ReactNode } from "react";
import { useRouter } from "@/i18n/navigation";
import { ArrowDown, ArrowUp, ArrowsDownUp, Info, Warning, WarningOctagon, type Icon } from "@phosphor-icons/react";
import { iconoDeDato } from "./iconos";
import { Estado, tonoDeEstado } from "./Estado";
import { cx } from "@/lib/format";

export type Column<T> = {
  key: string;
  header: string;
  numeric?: boolean;
  /** Papel en la tarjeta de celular: título, estado, dato (máximo 4) u oculto. */
  mobile?: "title" | "status" | "detail" | "hidden";
  render: (row: T) => ReactNode;
  /** Ícono del dato. Por defecto sale del encabezado (`iconoDeDato`): un dato, un ícono en todo el producto. `false` lo quita. */
  icon?: Icon | false;
  /** El dato en que el usuario se debe fijar (un valor a pagar o pagado): mismo tamaño, en semibold y color de texto. */
  emphasis?: boolean;
  /** En la tarjeta de celular ocupa todo el ancho (textos largos como «Qué sigue»). Por defecto según el encabezado. */
  wide?: boolean;
  /** Ícono que cambia por fila (tipo de vehículo, zona). Manda sobre `icon`. */
  iconFor?: (row: T) => Icon | undefined;
  /** Con esto la columna se puede ordenar desde su encabezado (tablet y escritorio). */
  sortValue?: (row: T) => string | number;
  /**
   * Aviso de la fila (una alerta, un motivo de rechazo). En la tarjeta de celular no va arriba como el estado:
   * baja al pie, en una franja de color con ícono, para que se lea como el reporte que es. Si la fila no tiene aviso
   * (`undefined`), la tarjeta muestra el valor normal de la columna arriba a la derecha (p. ej. «Sin alertas»).
   */
  alertFor?: (row: T) => { tone: "warning" | "error" | "neutral"; text: string } | undefined;
};

const tonosAviso = {
  warning: { clase: "bg-tertiary-tint text-on-tertiary-tint", Icono: Warning },
  error: { clase: "bg-danger-tint text-on-danger-tint", Icono: WarningOctagon },
  neutral: { clase: "bg-surface-subtle text-text-secondary", Icono: Info },
};

export type Orden = { key: string; dir: "asc" | "desc" };

type Props<T> = {
  columns: Column<T>[];
  rows: T[];
  rowKey: (row: T) => string;
  caption: string;
  actions?: (row: T) => ReactNode;
  loading?: boolean;
  empty?: ReactNode;
  /** K5: claves de las filas que están saliendo (de `useSalida`). */
  saliendo?: Set<string>;
  /**
   * Orden controlado: la pantalla ordena TODAS las filas con `ordenar()` antes de paginar.
   * Sin `onSort`, los encabezados no se pueden tocar.
   */
  sort?: Orden;
  onSort?: (orden: Orden) => void;
  /**
   * La fila entera lleva a su detalle con el puntero o el dedo. El botón «Ver» de la fila se queda:
   * es el camino del teclado y del lector de pantalla.
   */
  rowHref?: (row: T) => string;
  /**
   * Punto 7: `cards` muestra las tarjetas de celular en todos los tamaños. Para pantallas angostas
   * (las del residente), donde una tabla escondería las acciones tras el desplazamiento.
   */
  layout?: "table" | "cards";
  /** Punto 8: filas por página. Con más filas, la tabla pagina sola y muestra `Pagination` debajo. */
  pageSize?: number;
};

// Datos de texto largo: en la tarjeta de celular ocupan todo el ancho.
const anchos = new Set(["Qué sigue", "Nota", "Motivo", "Cambio", "Reglas", "Regla", "Qué es", "Descripción", "Detalle", "Respuesta"]);

/** El estado en texto (columna de estado en celular o clave `estado`) pasa al chip con color e ícono; si la pantalla ya da un elemento, se respeta. */
function valorDe<T>(c: Column<T>, row: T, esEstado: boolean): ReactNode {
  const v = c.render(row);
  // Solo un estado conocido se vuelve chip; una fecha o un plazo en la columna de estado se queda como texto.
  return esEstado && typeof v === "string" && tonoDeEstado(v) ? <Estado>{v}</Estado> : v;
}

/** Aviso de la fila como chip (tabla de tablet y escritorio): mismo tamaño que un estado, con su ícono. */
function ChipAviso({ tone, text }: { tone: keyof typeof tonosAviso; text: string }) {
  const { clase, Icono } = tonosAviso[tone];
  return (
    <span data-estado className={cx("inline-flex items-center gap-1 rounded-sm px-2 py-1 type-status whitespace-nowrap", clase)}>
      <Icono size={16} weight="bold" aria-hidden className="shrink-0" />
      {text}
    </span>
  );
}

function iconoDe<T>(c: Column<T>, row: T): Icon | undefined {
  if (c.iconFor) return c.iconFor(row);
  if (c.icon === false) return undefined;
  return c.icon ?? iconoDeDato(c.header);
}

/** Ordena todas las filas (antes de paginar) según el encabezado elegido. */
export function ordenar<T>(rows: T[], columns: Column<T>[], orden?: Orden): T[] {
  const col = orden && columns.find((c) => c.key === orden.key);
  if (!orden || !col?.sortValue) return rows;
  const v = col.sortValue;
  const signo = orden.dir === "asc" ? 1 : -1;
  return [...rows].sort((a, b) => {
    const x = v(a);
    const y = v(b);
    return (typeof x === "number" && typeof y === "number" ? x - y : String(x).localeCompare(String(y), "es", { numeric: true })) * signo;
  });
}

/** Un toque sobre un botón, enlace o campo de la fila hace lo suyo, no abre el detalle. */
const esControl = (e: MouseEvent) => (e.target as HTMLElement).closest("a, button, input, select, textarea, label");

/**
 * Tabla de datos. Tablet y escritorio: tabla con la primera columna fija y scroll horizontal (nada se corta).
 * Al desplazar, la columna fija muestra un borde para que se note que el resto pasa por debajo.
 * Celular: tarjetas de fila con el ícono y el identificador, el estado arriba y máximo 4 datos abajo, cada uno con su ícono.
 * Si la columna de estado trae `alertFor`, el aviso de la fila va al pie de la tarjeta en una franja de color.
 * Vacío y cargando van dentro de la misma caja; cargando se anuncia al lector de pantalla.
 */
export function DataTable<T>({ columns, rows, rowKey, caption, actions, loading, empty, saliendo, sort, onSort, rowHref, layout = "table", pageSize }: Props<T>) {
  const [pag, setPag] = useState(1);
  // Si un filtro deja menos filas, la página se ajusta a la última que existe.
  const paginaActual = pageSize ? Math.min(pag, Math.max(1, Math.ceil(rows.length / pageSize))) : 1;
  const todas = rows;
  rows = pageSize ? pagina(todas, paginaActual, pageSize) : todas;
  const router = useRouter();
  const [desplazada, setDesplazada] = useState(false);
  // Punto 7: si la tabla no cabe, la columna de acciones queda fija a la derecha con una línea que marca el corte.
  const caja = useRef<HTMLDivElement>(null);
  const [cortada, setCortada] = useState(false);
  const medir = (el: HTMLDivElement) => {
    setDesplazada(el.scrollLeft > 0);
    setCortada(el.scrollWidth - el.clientWidth - el.scrollLeft > 1);
  };
  useEffect(() => {
    const el = caja.current;
    if (!el) return;
    const ro = new ResizeObserver(() => medir(el));
    ro.observe(el);
    return () => ro.disconnect();
  }, []);
  const sale = (row: T) => saliendo?.has(rowKey(row));
  // K5: la fila se apaga en 200 ms y luego se quita del estado (las de abajo suben).
  const claseSalida = "motion-out pointer-events-none animate-[fade-out_var(--duration-base)_var(--ease-exit)_forwards]";
  const title = columns.find((c) => c.mobile === "title") ?? columns[0];
  const status = columns.find((c) => c.mobile === "status");
  const details = columns.filter((c) => c !== title && c !== status && c.mobile !== "hidden").slice(0, 4);
  const isEmpty = !loading && rows.length === 0;
  const fija = cx("sticky left-0 bg-surface", desplazada && "shadow-[inset_-2px_0_0_var(--color-divider)]");
  const abrir = (row: T) => (e: MouseEvent) => {
    if (!rowHref || esControl(e)) return;
    router.push(rowHref(row));
  };
  const filaTocable = rowHref && "cursor-pointer hover:bg-surface-hover [&:hover>td.sticky]:bg-surface-hover";
  const accionesFijas = cx("sticky right-0 bg-surface", cortada && "shadow-[inset_2px_0_0_var(--color-divider)]");
  // Textos largos («Qué sigue», «Motivo») bajan de línea en vez de ensanchar la tabla.
  const largo = (c: Column<T>) => c.wide ?? anchos.has(c.header);

  const encabezado = (c: Column<T>) => {
    if (!c.sortValue || !onSort) return c.header;
    const activa = sort?.key === c.key;
    const Icono = !activa ? ArrowsDownUp : sort.dir === "asc" ? ArrowUp : ArrowDown;
    return (
      <button
        type="button"
        onClick={() => onSort({ key: c.key, dir: activa && sort.dir === "asc" ? "desc" : "asc" })}
        className={cx(
          "-mx-2 inline-flex h-control-sm items-center gap-1 rounded-md px-2 hover:bg-surface-hover active:bg-primary-tint",
          activa && "text-text",
          c.numeric && "flex-row-reverse",
        )}
      >
        {c.header}
        <Icono size={16} aria-hidden className={activa ? undefined : "text-text-tertiary"} />
      </button>
    );
  };

  return (
    <>
    <div className="overflow-hidden rounded-lg bg-surface shadow-card">
      {/* Siempre montada: anuncia la carga y su fin. */}
      <p role="status" className="sr-only">
        {loading ? `Cargando ${caption.toLowerCase()}` : ""}
      </p>
      {/* Tablet y escritorio */}
      <div ref={caja} className={cx("relative hidden overflow-x-auto", layout === "table" && "tablet:block")} onScroll={(e) => medir(e.currentTarget)}>
        <table className="w-full type-body-sm" aria-busy={loading || undefined}>
          <caption className="sr-only">{caption}</caption>
          <thead>
            <tr className="bg-surface text-left type-caption font-medium text-text-secondary">
              {columns.map((c, i) => (
                <th
                  key={c.key}
                  scope="col"
                  aria-sort={sort?.key === c.key ? (sort.dir === "asc" ? "ascending" : "descending") : undefined}
                  className={cx("px-4 py-3", largo(c) ? "min-w-48" : "whitespace-nowrap", c.numeric && "text-right", i === 0 && fija)}
                >
                  {encabezado(c)}
                </th>
              ))}
              {actions && (
                <th scope="col" className={cx("px-4 py-3", accionesFijas)}>
                  <span className="sr-only">Acciones</span>
                </th>
              )}
            </tr>
          </thead>
          {/* W6: al llegar los datos, el contenido entra con un cambio de opacidad. */}
          <tbody className={loading ? undefined : "animate-[fade-in_var(--duration-base)_var(--ease-enter)]"}>
            {loading &&
              Array.from({ length: 3 }, (_, r) => (
                <tr key={r} className="border-t-2 border-divider">
                  {columns.map((c) => (
                    <td key={c.key} className="px-4 py-3">
                      <Skeleton className="h-4 w-20" />
                    </td>
                  ))}
                  {actions && <td />}
                </tr>
              ))}
            {!loading &&
              rows.map((row) => (
                <tr key={rowKey(row)} onClick={abrir(row)} className={cx("border-t-2 border-divider", filaTocable, sale(row) && claseSalida)}>
                  {columns.map((c, i) => {
                    const Ic = c === title ? iconoDe(c, row) : undefined;
                    return (
                      <td
                        key={c.key}
                        className={cx(
                          "px-4 py-3 align-middle",
                          largo(c) ? "max-w-80 min-w-48" : "whitespace-nowrap",
                          c.numeric && "text-right tabular-nums",
                          c.emphasis && "font-semibold text-text",
                          i === 0 && fija,
                          // Una columna de estado: todos los chips al ancho del más largo, alineados.
                          (c === status || c.key === "estado") && "[&>[data-estado]]:flex [&>[data-estado]]:w-full",
                        )}
                      >
                        {c.alertFor?.(row) && c.alertFor(row)!.tone !== "neutral" ? (
                          <ChipAviso {...c.alertFor(row)!} />
                        ) : Ic ? (
                          <span className="inline-flex items-center gap-2">
                            <Ic size={20} aria-hidden className="shrink-0 text-text-tertiary" />
                            {c.render(row)}
                          </span>
                        ) : (
                          valorDe(c, row, c === status || c.key === "estado")
                        )}
                      </td>
                    );
                  })}
                  {actions && (
                    <td className={cx("px-4 py-1 whitespace-nowrap", accionesFijas)}>
                      <div className="flex items-center justify-end gap-2 [&_div]:flex-nowrap">{actions(row)}</div>
                    </td>
                  )}
                </tr>
              ))}
            {isEmpty && (
              <tr className="border-t-2 border-divider">
                <td colSpan={columns.length + (actions ? 1 : 0)} className="px-4 py-12">
                  {empty}
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {/* Celular: tarjetas de fila */}
      <ul aria-label={caption} aria-busy={loading || undefined} className={cx("divide-y-2 divide-divider", layout === "table" && "tablet:hidden", !loading && "animate-[fade-in_var(--duration-base)_var(--ease-enter)]")}>
        {loading &&
          Array.from({ length: 3 }, (_, r) => (
            <li key={r} className="flex flex-col gap-3 p-4">
              <Skeleton className="h-5 w-32" />
              <Skeleton className="h-4 w-48" />
            </li>
          ))}
        {!loading &&
          rows.map((row) => {
            const IconoTitulo = iconoDe(title, row);
            const aviso = status?.alertFor?.(row);
            return (
            <li key={rowKey(row)} onClick={abrir(row)} className={cx("flex flex-col gap-3 p-4", rowHref && "cursor-pointer active:bg-surface-hover", sale(row) && claseSalida)}>
              <div className="flex items-center gap-3">
                {IconoTitulo && (
                  <span aria-hidden className="flex size-10 shrink-0 items-center justify-center rounded-md bg-primary-tint text-primary">
                    <IconoTitulo size={24} />
                  </span>
                )}
                <span className="min-w-0 flex-1 type-label text-text">{title.render(row)}</span>
                {/* El estado ocupa hasta la mitad y baja de línea si es largo; nunca se monta sobre el título. */}
                {status && !aviso && <span className="max-w-1/2 text-right type-body-sm">{valorDe(status, row, true)}</span>}
              </div>
              {details.length > 0 && (
                <dl className="grid grid-cols-2 gap-x-4 gap-y-3">
                  {details.map((c) => {
                    const v = c.render(row);
                    // Sin valor no se muestra la etiqueta sola.
                    if (v === null || v === undefined || v === false || v === "") return null;
                    const Ic = iconoDe(c, row);
                    // El ícono de cada dato va en una columna de 40 px, centrado bajo el ícono grande del título.
                    return (
                      // Dentro de <dl> cada grupo es un div con solo <dt> y <dd>: el ícono va dentro del <dt>.
                      <div key={c.key} className={cx("relative flex min-w-0 flex-col pl-13", (c.wide ?? anchos.has(c.header)) && "col-span-2")}>
                        <dt className="type-caption text-text-tertiary">
                          <span aria-hidden className="absolute top-1 left-0 flex w-10 justify-center text-text-tertiary">
                            {Ic && <Ic size={20} />}
                          </span>
                          {c.header}
                        </dt>
                        <dd className={cx("type-body-sm wrap-anywhere", c.numeric && "tabular-nums", c.emphasis && "font-semibold text-text")}>{c.key === "estado" && typeof v === "string" && tonoDeEstado(v) ? <Estado>{v}</Estado> : v}</dd>
                      </div>
                    );
                  })}
                </dl>
              )}
              {/* El aviso va al pie, antes de las acciones: se lee después de saber de qué fila se trata. */}
              {aviso && (() => {
                const { clase, Icono } = tonosAviso[aviso.tone];
                return (
                  <p className={cx("flex items-start gap-2 rounded-md px-3 py-2 type-body-sm font-medium", clase)}>
                    <Icono size={20} aria-hidden className="shrink-0" />
                    <span>
                      <span className="sr-only">{status!.header}: </span>
                      {aviso.text}
                    </span>
                  </p>
                );
              })()}
              {/* Acciones de la fila: sin borde y con un relleno tenue para que se vea el área que se toca. Sin línea encima:
                  la única línea es la que separa una tarjeta de otra. */}
              {actions && (
                <div className="flex flex-wrap gap-2 [&_:is(a,button)]:border-transparent [&>*]:flex-1 [&_:is(a,button)]:min-w-0 [&_:is(a,button)]:flex-1 [&_div]:min-w-0 [&_:is(a,button)]:justify-center [&_:is(a,button)]:bg-surface-subtle [&_:is(a,button):hover]:bg-surface-hover">
                  {actions(row)}
                </div>
              )}
            </li>
            );
          })}
        {isEmpty && <li className="px-4 py-12">{empty}</li>}
      </ul>
    </div>
    {pageSize && !loading && <Pagination page={paginaActual} pageSize={pageSize} total={todas.length} onChange={setPag} label={`Páginas de ${caption.toLowerCase()}`} />}
    </>
  );
}

export function Skeleton({ className }: { className?: string }) {
  return <span aria-hidden className={cx("block animate-skeleton rounded-sm bg-divider", className)} />;
}

export function EmptyState({ title, description, action }: { title: string; description?: string; action?: ReactNode }) {
  return (
    <div className="mx-auto flex max-w-empty flex-col items-center gap-2 text-center">
      <p className="type-title-3">{title}</p>
      {description && <p className="type-body-sm text-text-secondary">{description}</p>}
      {/* Con dos acciones, ambas miden lo mismo (la más ancha): una sobre otra en celular, lado a lado desde tablet. */}
      {action && <div className="mt-2 inline-grid auto-cols-fr gap-2 tablet:grid-flow-col [&>*]:w-full [&>*]:justify-center">{action}</div>}
    </div>
  );
}
