"use client";

import { useId, useState, type Ref, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from "react";
import { CaretDown, WarningCircle, X } from "@phosphor-icons/react";
import { cx } from "@/lib/format";
import { FechaField } from "./Fecha";

type Common = { label: string; help?: string; error?: string; className?: string };

/**
 * Borde 2 px; hover solo con puntero; foco con anillo; error en rojo con ícono;
 * deshabilitado y solo lectura en superficie suave. El solo lectura se pasa como dato,
 * no con `:read-only`, porque un <select> siempre cumple `:read-only`.
 */
export const controlClass = (error?: string, readOnly?: boolean) =>
  cx(
    "w-full rounded-md border-2 bg-surface px-3 type-body text-text placeholder:text-text-tertiary",
    "transition-colors duration-(--duration-fast) ease-standard",
    "focus-visible:border-primary",
    "disabled:cursor-not-allowed disabled:border-divider disabled:bg-surface-subtle disabled:text-text-tertiary",
    error
      ? "border-danger"
      : readOnly
        ? "border-divider bg-surface-subtle"
        : "border-border-control hover:border-text-secondary",
  );

/** Ayuda o error bajo un campo o un grupo de opciones. El error lleva ícono: nunca solo color. */
export function FieldNote({ id, error, help }: { id: string; error?: string; help?: string }) {
  if (!error && !help) return null;
  // Con error, la ayuda sigue debajo: dice cómo corregirlo.
  return (
    <div id={id} className="flex flex-col gap-1 type-body-sm">
      {error && (
        <p className="flex items-start gap-1 text-danger">
          <WarningCircle size={16} weight="fill" aria-hidden className="shrink-0" />
          {error}
        </p>
      )}
      {help && <p className="text-text-secondary">{help}</p>}
    </div>
  );
}

function Shell({ id, label, help, error, required, className, extra, children }: Common & { id: string; required?: boolean; extra?: ReactNode; children: ReactNode }) {
  const note = error || help;
  return (
    <div className={cx("flex flex-col gap-2", className)}>
      <label id={`${id}-label`} htmlFor={id} className="type-label text-text">
        {label}
        {required && (
          <span aria-hidden className="text-danger">
            {" "}*
          </span>
        )}
      </label>
      {children}
      {(note || extra) && (
        <div className="flex items-start justify-between gap-4">
          {note ? (
            <FieldNote id={`${id}-note`} error={error} help={help} />
          ) : (
            <span />
          )}
          {extra}
        </div>
      )}
    </div>
  );
}

function aria(id: string, help?: string, error?: string) {
  return {
    "aria-invalid": error ? true : undefined,
    "aria-describedby": error || help ? `${id}-note` : undefined,
  } as const;
}

type FieldProps = Common & InputHTMLAttributes<HTMLInputElement> & {
  /** lg = 56 px con texto de 18, para búsqueda en portería. */
  fieldSize?: "md" | "lg";
  /** Para devolver el foco al campo (portería: siguiente placa). */
  ref?: Ref<HTMLInputElement>;
  /** Botón para borrar lo escrito, visible cuando hay texto. Quien lo usa limpia el valor y devuelve el foco. */
  onClear?: () => void;
};

export function Field({ label, help, error, className, id, fieldSize = "md", onClear, ...rest }: FieldProps) {
  const auto = useId();
  const fid = id ?? auto;
  // Fecha: desplegable propio con calendario (CEO, 2026-12-14), no el selector nativo.
  if (rest.type === "date") {
    const { value, defaultValue, onChange, min, max, required, disabled, name } = rest;
    return (
      <Shell id={fid} label={label} help={help} error={error} required={required} className={className}>
        <FechaField
          id={fid}
          label={label}
          name={name}
          value={value === undefined ? undefined : String(value)}
          defaultValue={defaultValue === undefined ? undefined : String(defaultValue)}
          onChange={onChange}
          min={min === undefined ? undefined : String(min)}
          max={max === undefined ? undefined : String(max)}
          required={required}
          disabled={disabled}
          error={error}
          claseControl={controlClass(error)}
          describedBy={aria(fid, help, error)["aria-describedby"]}
        />
      </Shell>
    );
  }
  const input = (
    <input
      id={fid}
      className={cx(controlClass(error, rest.readOnly), fieldSize === "lg" ? "h-control-lg py-3 type-body-lg" : "h-control-md py-2", onClear && (fieldSize === "lg" ? "pr-14" : "pr-12"))}
      {...aria(fid, help, error)}
      {...rest}
    />
  );
  return (
    <Shell id={fid} label={label} help={help} error={error} required={rest.required} className={className}>
      {onClear ? (
        <div className="relative">
          {input}
          {Boolean(rest.value) && (
            <button
              type="button"
              aria-label={`Borrar ${label.toLowerCase()}`}
              onClick={onClear}
              className={cx(
                "absolute top-1/2 right-1 inline-flex -translate-y-1/2 items-center justify-center rounded-md text-text-secondary hover:bg-surface-hover active:bg-primary-tint",
                fieldSize === "lg" ? "size-control-md" : "size-control-sm before:absolute before:-inset-1 before:content-['']",
              )}
            >
              <X size={20} aria-hidden />
            </button>
          )}
        </div>
      ) : (
        input
      )}
    </Shell>
  );
}

export function TextArea({ label, help, error, className, id, maxLength, onChange, defaultValue, ...rest }: Common & TextareaHTMLAttributes<HTMLTextAreaElement>) {
  const auto = useId();
  const fid = id ?? auto;
  const [escrito, setEscrito] = useState(String(defaultValue ?? "").length);
  // Con `value` (texto que ya venía o que la pantalla limpia) se cuenta lo que se ve, no lo último que se escribió.
  const count = rest.value === undefined ? escrito : String(rest.value).length;
  const counter = maxLength ? (
    <span className="shrink-0 type-caption text-text-tertiary tabular-nums" aria-live="polite">
      {count} / {maxLength}
    </span>
  ) : null;
  return (
    <Shell id={fid} label={label} help={help} error={error} required={rest.required} className={className} extra={counter}>
      <textarea
        id={fid}
        rows={4}
        maxLength={maxLength}
        defaultValue={defaultValue}
        onChange={(e) => {
          setEscrito(e.target.value.length);
          onChange?.(e);
        }}
        className={cx(controlClass(error, rest.readOnly), "min-h-24 py-2")}
        {...aria(fid, help, error)}
        {...rest}
      />
    </Shell>
  );
}

/**
 * Selector nativo: en celular abre el selector del sistema. Con más de 10 opciones se usará uno con buscador.
 * `controlClassName` limita solo el control (por ejemplo `max-w-filter`) sin partir la etiqueta ni la ayuda.
 */
export function Select({ label, help, error, className, controlClassName, id, children, ...rest }: Common & SelectHTMLAttributes<HTMLSelectElement> & { controlClassName?: string }) {
  const auto = useId();
  const fid = id ?? auto;
  return (
    <Shell id={fid} label={label} help={help} error={error} required={rest.required} className={className}>
      <div className={cx("relative", controlClassName)}>
        <select id={fid} className={cx(controlClass(error), "h-control-md appearance-none pr-10")} {...aria(fid, help, error)} {...rest}>
          {children}
        </select>
        <CaretDown size={20} aria-hidden className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-text-secondary" />
      </div>
    </Shell>
  );
}

/** Solo los dígitos, sin ceros a la izquierda. */
const soloDigitos = (t: string) => t.replace(/\D/g, "").replace(/^0+(?=\d)/, "");
/** 1840000 → 1.840.000 */
const conPuntos = (d: string) => d.replace(/\B(?=(\d{3})+(?!\d))/g, ".");

type MoneyFieldProps = Common &
  Omit<InputHTMLAttributes<HTMLInputElement>, "value" | "defaultValue" | "onChange" | "type" | "inputMode"> & {
    /** Solo dígitos: «1840000». */
    value?: string;
    defaultValue?: string;
    /** Recibe solo dígitos. */
    onValueChange?: (digitos: string) => void;
  };

/**
 * Monto en pesos: «$» fijo y puntos de miles mientras se escribe. El estado guarda solo dígitos.
 * Si el campo va en un formulario con `name`, el valor enviado lleva puntos: quita lo que no sea dígito al leerlo.
 * Ancho: es un campo corto, va en `max-w-filter`.
 */
export function MoneyField({ label, help, error, className, id, value, defaultValue, onValueChange, ...rest }: MoneyFieldProps) {
  const auto = useId();
  const fid = id ?? auto;
  const [interno, setInterno] = useState(soloDigitos(defaultValue ?? ""));
  const digitos = value !== undefined ? soloDigitos(value) : interno;
  return (
    <Shell id={fid} label={label} help={help} error={error} required={rest.required} className={className}>
      <div className="relative">
        <span aria-hidden className="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 type-body text-text-secondary">
          $
        </span>
        <input
          id={fid}
          type="text"
          inputMode="numeric"
          autoComplete="off"
          value={conPuntos(digitos)}
          onChange={(e) => {
            const el = e.target;
            // Conserva el cursor: cuenta los dígitos a su izquierda y lo ubica tras el mismo número de dígitos.
            const antes = soloDigitos(el.value.slice(0, el.selectionStart ?? el.value.length)).length;
            const d = soloDigitos(el.value);
            if (value === undefined) setInterno(d);
            onValueChange?.(d);
            requestAnimationFrame(() => {
              const f = conPuntos(d);
              let pos = 0;
              for (let n = 0; pos < f.length && n < antes; pos++) if (/\d/.test(f[pos])) n++;
              el.setSelectionRange(pos, pos);
            });
          }}
          className={cx(controlClass(error, rest.readOnly), "h-control-md pl-8 tabular-nums")}
          {...aria(fid, help, error)}
          {...rest}
        />
      </div>
    </Shell>
  );
}
