"use client";

import { useEffect, useId, useRef, useState, type ChangeEvent, type KeyboardEvent, type ReactNode } from "react";
import { CalendarBlank, CaretLeft, CaretRight } from "@phosphor-icons/react";
import { cx } from "@/lib/format";
import { useHoy } from "@/lib/useHoy";
import { Button } from "./Button";

/**
 * Fechas del sistema: el mes en una grilla (`GrillaMes`), el campo con desplegable (`FechaField`) y el
 * calendario fijo (`Calendario`, en su archivo). Los tres comparten la misma grilla, el mismo teclado y los
 * mismos estados: hoy con borde, elegido en azul noche, fuera de rango en gris.
 *
 * Teclado (patrón de grilla de fechas de la WAI): flechas día a día y semana a semana, Inicio y Fin para el
 * comienzo y el final de la semana, RePág y AvPág para el mes anterior y el siguiente, Enter o Espacio para elegir.
 */

export const MESES = ["Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"];
const DIAS = [
  ["Lun", "Lunes"],
  ["Mar", "Martes"],
  ["Mié", "Miércoles"],
  ["Jue", "Jueves"],
  ["Vie", "Viernes"],
  ["Sáb", "Sábado"],
  ["Dom", "Domingo"],
];

const pad = (n: number) => String(n).padStart(2, "0");
const utc = (d: string) => new Date(`${d}T12:00:00Z`);
const iso = (f: Date) => `${f.getUTCFullYear()}-${pad(f.getUTCMonth() + 1)}-${pad(f.getUTCDate())}`;

export const sumarMes = (mes: string, n: number) => {
  const [a, m] = mes.split("-").map(Number);
  const f = new Date(Date.UTC(a, m - 1 + n, 1));
  return `${f.getUTCFullYear()}-${pad(f.getUTCMonth() + 1)}`;
};
const sumarDia = (d: string, n: number) => {
  const f = utc(d);
  f.setUTCDate(f.getUTCDate() + n);
  return iso(f);
};
/** Lunes = 0 … Domingo = 6. */
const diaSemana = (d: string) => (utc(d).getUTCDay() + 6) % 7;
export const nombreMes = (mes: string) => {
  const [a, m] = mes.split("-").map(Number);
  return `${MESES[m - 1]} de ${a}`;
};
/** «Martes 15 de Diciembre de 2026». */
export const fechaLarga = (d: string) => `${DIAS[diaSemana(d)][1]} ${Number(d.slice(8))} de ${MESES[Number(d.slice(5, 7)) - 1]} de ${d.slice(0, 4)}`;
/** «Mar 15 Dic 2026». */
const fechaCampo = (d: string) => `${DIAS[diaSemana(d)][0]} ${Number(d.slice(8))} ${MESES[Number(d.slice(5, 7)) - 1].slice(0, 3)} ${d.slice(0, 4)}`;

function semanas(mes: string): (string | null)[][] {
  const [a, m] = mes.split("-").map(Number);
  const total = new Date(Date.UTC(a, m, 0)).getUTCDate();
  const celdas: (string | null)[] = Array(diaSemana(`${mes}-01`)).fill(null);
  for (let i = 1; i <= total; i++) celdas.push(`${mes}-${pad(i)}`);
  while (celdas.length % 7) celdas.push(null);
  return Array.from({ length: celdas.length / 7 }, (_, i) => celdas.slice(i * 7, i * 7 + 7));
}

/** Encabezado del mes: anterior, nombre (anunciado al cambiar) y siguiente. */
export function CabeceraMes({ id, mes, onMes, desde, hasta, extra, grande }: { id: string; mes: string; onMes: (m: string) => void; desde?: string; hasta?: string; extra?: ReactNode; grande?: boolean }) {
  return (
    <div className="flex flex-wrap items-center gap-2">
      <h3 id={id} aria-live="polite" className={cx("min-w-40 flex-1", grande ? "type-title-3" : "type-label")}>
        {nombreMes(mes)}
      </h3>
      {extra}
      <Button variant="ghost" size="sm" icon={CaretLeft} iconOnly label="Mes anterior" disabled={desde !== undefined && mes <= desde} onClick={() => onMes(sumarMes(mes, -1))} />
      <Button variant="ghost" size="sm" icon={CaretRight} iconOnly label="Mes siguiente" disabled={hasta !== undefined && mes >= hasta} onClick={() => onMes(sumarMes(mes, 1))} />
    </div>
  );
}

export function GrillaMes({
  mes,
  onMes,
  tituloId,
  elegido,
  onElegir,
  min,
  max,
  desactivado,
  marcas,
  textoMarca,
  amplio,
  enfocar,
}: {
  /** «2026-12» */
  mes: string;
  onMes: (mes: string) => void;
  /** id del título del mes: nombra la grilla. */
  tituloId: string;
  elegido: string | null;
  onElegir: (dia: string) => void;
  min?: string;
  max?: string;
  /** Días que no se pueden elegir aunque estén en rango (cerrados, festivos). */
  desactivado?: (dia: string) => boolean;
  /** Días con algo: «2026-12-13» → 2. */
  marcas?: Record<string, number>;
  textoMarca?: (n: number) => string;
  /** Celdas altas con el número arriba y la marca abajo: el calendario fijo. */
  amplio?: boolean;
  /** Pone el foco en el día activo al montar (al abrir el desplegable). */
  enfocar?: boolean;
}) {
  const HOY = useHoy();
  const fuera = (d: string) => (min !== undefined && d < min) || (max !== undefined && d > max) || Boolean(desactivado?.(d));
  const inicial = () => {
    for (const d of [elegido, HOY, `${mes}-01`]) if (d && d.startsWith(mes)) return d;
    return `${mes}-01`;
  };
  const [activo, setActivo] = useState(inicial);
  // Si cambian el mes con las flechas de la cabecera, el día activo pasa a ese mes.
  const activoDelMes = activo.startsWith(mes) ? activo : inicial();
  const grilla = useRef<HTMLTableElement>(null);
  const moverFoco = useRef(Boolean(enfocar));

  useEffect(() => {
    if (!moverFoco.current) return;
    moverFoco.current = false;
    grilla.current?.querySelector<HTMLButtonElement>(`[data-dia="${activoDelMes}"]`)?.focus();
  }, [activoDelMes]);

  const ir = (d: string) => {
    if (min && d < min && !d.startsWith(mes)) return;
    if (max && d > max && !d.startsWith(mes)) return;
    moverFoco.current = true;
    setActivo(d);
    if (!d.startsWith(mes)) onMes(d.slice(0, 7));
  };

  const tecla = (e: KeyboardEvent<HTMLButtonElement>, d: string) => {
    const mapa: Record<string, () => string> = {
      ArrowLeft: () => sumarDia(d, -1),
      ArrowRight: () => sumarDia(d, 1),
      ArrowUp: () => sumarDia(d, -7),
      ArrowDown: () => sumarDia(d, 7),
      Home: () => sumarDia(d, -diaSemana(d)),
      End: () => sumarDia(d, 6 - diaSemana(d)),
      PageUp: () => `${sumarMes(d.slice(0, 7), -1)}-01`,
      PageDown: () => `${sumarMes(d.slice(0, 7), 1)}-01`,
    };
    const f = mapa[e.key];
    if (!f) return;
    e.preventDefault();
    ir(f());
  };

  return (
    <table ref={grilla} role="grid" aria-labelledby={tituloId} className="w-full table-fixed border-separate border-spacing-1">
      <thead>
        <tr>
          {DIAS.map(([corto, largo]) => (
            <th key={corto} scope="col" abbr={largo} className="pb-1 text-center type-caption font-normal text-text-secondary">
              {corto}
            </th>
          ))}
        </tr>
      </thead>
      <tbody>
        {semanas(mes).map((fila, i) => (
          <tr key={i}>
            {fila.map((d, j) => {
              if (!d) return <td key={j} role="gridcell" />;
              const n = marcas?.[d] ?? 0;
              const esHoy = d === HOY;
              const sel = d === elegido;
              const off = fuera(d);
              return (
                <td key={d} role="gridcell" aria-selected={sel} className="relative">
                  <button
                    type="button"
                    data-dia={d}
                    tabIndex={d === activoDelMes ? 0 : -1}
                    aria-disabled={off || undefined}
                    aria-current={esHoy ? "date" : undefined}
                    aria-label={`${fechaLarga(d)}${esHoy ? ", hoy" : ""}${n && textoMarca ? `, ${textoMarca(n)}` : ""}${off ? ", no disponible" : ""}`}
                    onClick={() => {
                      setActivo(d);
                      if (!off) onElegir(d);
                    }}
                    onKeyDown={(e) => tecla(e, d)}
                    className={cx(
                      "relative flex w-full rounded-md tabular-nums transition-colors duration-(--duration-fast) ease-standard",
                      amplio ? "min-h-16 flex-col items-start justify-between p-2 tablet:min-h-20" : "h-11 items-center justify-center",
                      sel
                        ? "bg-primary font-semibold text-on-primary"
                        : off
                          ? "cursor-not-allowed text-text-tertiary"
                          : cx("text-text hover:bg-primary-tint active:bg-primary-tint", amplio && "bg-surface-subtle"),
                      esHoy && !sel && "font-semibold text-primary shadow-[inset_0_0_0_2px_var(--color-primary)]",
                    )}
                  >
                    <span className={cx(amplio ? "type-body" : "type-body", off && !sel && "line-through")}>{Number(d.slice(8))}</span>
                  </button>
                  {/* La cantidad va fuera del botón: ya está en su nombre y así no se lee dos veces. */}
                  {amplio && n > 0 && (
                    <span
                      aria-hidden
                      className={cx(
                        "pointer-events-none absolute bottom-2 left-2 inline-flex min-w-6 items-center justify-center rounded-full px-2 type-caption font-semibold",
                        sel ? "bg-on-primary text-primary" : "bg-primary text-on-primary",
                      )}
                    >
                      {n}
                    </span>
                  )}
                </td>
              );
            })}
          </tr>
        ))}
      </tbody>
    </table>
  );
}

type FechaFieldProps = {
  label: string;
  name?: string;
  id?: string;
  value?: string;
  defaultValue?: string;
  onChange?: (e: ChangeEvent<HTMLInputElement>) => void;
  min?: string;
  max?: string;
  required?: boolean;
  disabled?: boolean;
  error?: string;
  help?: string;
  className?: string;
  /** Lo pone `Field`: el borde y el estado de error de los campos. */
  claseControl: string;
  describedBy?: string;
};

/**
 * Campo de fecha con desplegable propio (CEO, 2026-12-14): reemplaza al selector nativo, que en cada
 * navegador se ve distinto. Lo usa `Field` cuando `type="date"`, así que las pantallas no cambian.
 * Manda el valor en un <input type="hidden"> con el mismo `name` y llama `onChange` con `{ target: { value } }`.
 */
export function FechaField({ label, name, id, value, defaultValue, onChange, min, max, required, disabled, error, claseControl, describedBy }: FechaFieldProps) {
  const auto = useId();
  const tituloId = `${auto}-mes`;
  const HOY = useHoy();
  const [propio, setPropio] = useState(defaultValue ?? "");
  const valor = value ?? propio;
  const [abierto, setAbierto] = useState(false);
  const [mes, setMes] = useState((valor || (min && min > HOY ? min : HOY)).slice(0, 7));
  const caja = useRef<HTMLDivElement>(null);
  const boton = useRef<HTMLButtonElement>(null);
  // Dentro de un diálogo el desplegable va en el flujo: así no lo corta el scroll del diálogo.
  const [enFlujo, setEnFlujo] = useState(false);

  useEffect(() => {
    if (!abierto) return;
    const fuera = (e: PointerEvent) => {
      if (!caja.current?.contains(e.target as Node)) setAbierto(false);
    };
    // Escape cierra solo el desplegable. Va en `window` y en captura para llegar antes que el diálogo
    // que lo contiene (Radix escucha en `document`), que si no se cerraría también.
    const esc = (e: globalThis.KeyboardEvent) => {
      if (e.key !== "Escape") return;
      e.stopPropagation();
      setAbierto(false);
      boton.current?.focus();
    };
    document.addEventListener("pointerdown", fuera);
    window.addEventListener("keydown", esc, true);
    return () => {
      document.removeEventListener("pointerdown", fuera);
      window.removeEventListener("keydown", esc, true);
    };
  }, [abierto]);

  const cerrar = () => {
    setAbierto(false);
    boton.current?.focus();
  };
  const elegir = (d: string) => {
    setPropio(d);
    onChange?.({ target: { value: d, name }, currentTarget: { value: d, name } } as unknown as ChangeEvent<HTMLInputElement>);
    cerrar();
  };
  const hoyValido = (!min || HOY >= min) && (!max || HOY <= max);

  return (
    <div
      ref={caja}
      className="relative"
    >
      <button
        ref={boton}
        id={id}
        type="button"
        disabled={disabled}
        aria-haspopup="dialog"
        aria-expanded={abierto}
        // Se nombra con la etiqueta del campo y la fecha visible: lo que se lee es lo que se ve.
        aria-labelledby={id ? `${id}-label ${id}-valor` : undefined}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        onClick={() => {
          setMes((valor || (min && min > HOY ? min : HOY)).slice(0, 7));
          setEnFlujo(Boolean(caja.current?.closest('[role="dialog"]')));
          setAbierto((a) => !a);
        }}
        className={cx(claseControl, "flex h-control-md items-center justify-between gap-2 py-2 text-left", abierto && "border-primary")}
      >
        <span id={id ? `${id}-valor` : undefined} className={cx("truncate", !valor && "text-text-tertiary")}>{valor ? fechaCampo(valor) : "Elige una fecha"}
          {required && <span className="sr-only">, obligatorio</span>}
        </span>
        <CalendarBlank size={20} aria-hidden className="shrink-0 text-text-secondary" />
      </button>
      <input type="hidden" name={name} value={valor} />
      {abierto && (
        <div
          ref={(el) => {
            // Al abrir queda completo a la vista; el margen deja libre la barra de navegación de abajo.
            el?.scrollIntoView({ block: "nearest" });
          }}
          role="dialog"
          aria-label={`Elegir ${label.charAt(0).toLowerCase()}${label.slice(1)}`}
          className={cx(
            "flex w-full min-w-72 scroll-mb-24 flex-col gap-2 rounded-lg border-2 border-divider bg-surface p-2 shadow-floating tablet:w-80 tablet:p-3",
            enFlujo ? "mt-2" : "absolute top-full left-0 z-(--z-overlay) mt-2",
          )}
        >
          <CabeceraMes id={tituloId} mes={mes} onMes={setMes} desde={min?.slice(0, 7)} hasta={max?.slice(0, 7)} />
          <GrillaMes mes={mes} onMes={setMes} tituloId={tituloId} elegido={valor || null} onElegir={elegir} min={min} max={max} enfocar />
          <div className="flex justify-between gap-2 border-t-2 border-divider pt-2">
            <Button variant="ghost" size="sm" disabled={!hoyValido} onClick={() => elegir(HOY)}>
              Hoy
            </Button>
            <Button variant="ghost" size="sm" onClick={cerrar}>
              Cerrar
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}
