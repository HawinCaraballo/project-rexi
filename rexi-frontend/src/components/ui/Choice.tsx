"use client";

import { useId, type InputHTMLAttributes, type ReactNode } from "react";
import { FieldNote } from "./Field";
import { cx } from "@/lib/format";

type ChoiceProps = Omit<InputHTMLAttributes<HTMLInputElement>, "type"> & { label: string; help?: string };

/** Casilla u opción única nativa: fila de 44 px, ayuda alineada con el texto. */
function Choice({ type, label, help, className, id, ...rest }: ChoiceProps & { type: "checkbox" | "radio" }) {
  const auto = useId();
  const fid = id ?? auto;
  return (
    <div className={cx("flex flex-col", className)}>
      <label htmlFor={fid} className="relative flex min-h-target cursor-pointer items-center gap-3 type-body has-disabled:cursor-not-allowed has-disabled:text-text-tertiary">
        <input id={fid} type={type} className="size-5 shrink-0 cursor-pointer accent-primary disabled:cursor-not-allowed" aria-describedby={help ? `${fid}-help` : undefined} {...rest} />
        <span>
          {label}
          {rest.required && (
            <span aria-hidden className="text-danger">
              {" "}*
            </span>
          )}
        </span>
      </label>
      {help && (
        <p id={`${fid}-help`} className="-mt-2 pl-8 type-body-sm text-text-secondary">
          {help}
        </p>
      )}
    </div>
  );
}

export const Checkbox = (p: ChoiceProps) => <Choice type="checkbox" {...p} />;

/**
 * Grupo de opciones o casillas: `fieldset` + `legend`, con `*`, ayuda y error del grupo
 * («Elige un medio de pago»). El error va debajo de la leyenda, antes de las opciones.
 */
export function ChoiceGroup({ legend, required, help, error, children, className }: { legend: string; required?: boolean; help?: string; error?: string; children: ReactNode; className?: string }) {
  const id = useId();
  return (
    <fieldset aria-describedby={help || error ? `${id}-note` : undefined} aria-invalid={error ? true : undefined} className={cx("flex flex-col gap-2", className)}>
      <legend className="mb-2 type-label text-text">
        {legend}
        {required && (
          <span aria-hidden className="text-danger">
            {" "}*
          </span>
        )}
      </legend>
      <FieldNote id={`${id}-note`} error={error} help={help} />
      {children}
    </fieldset>
  );
}
export const Radio = (p: ChoiceProps) => <Choice type="radio" {...p} />;

/** Interruptor: para reglas que se aplican al instante (A8). */
export function Switch({
  label,
  help,
  checked,
  onChange,
  disabled,
}: {
  label: string;
  help?: string;
  checked: boolean;
  onChange: (v: boolean) => void;
  disabled?: boolean;
}) {
  const id = useId();
  return (
    <div className="flex flex-col">
      <div className="flex min-h-target items-center justify-between gap-4">
        {/* Tocar el texto también cambia el interruptor. */}
        <span id={`${id}-label`} onClick={() => !disabled && onChange(!checked)} className={cx("type-label", disabled ? "text-text-tertiary" : "cursor-pointer")}>
          {label}
        </span>
        <button
          type="button"
          role="switch"
          aria-checked={checked}
          aria-labelledby={`${id}-label`}
          aria-describedby={help ? `${id}-help` : undefined}
          disabled={disabled}
          onClick={() => onChange(!checked)}
          className={cx(
            "relative h-6 w-11 shrink-0 rounded-full transition-colors duration-(--duration-fast) ease-standard",
            "before:absolute before:-inset-2.5 before:content-['']",
            "disabled:cursor-not-allowed disabled:opacity-50",
            checked ? "bg-primary" : "bg-border-control",
          )}
        >
          <span
            aria-hidden
            className={cx(
              "absolute top-0.5 left-0.5 size-5 rounded-full bg-white transition-transform duration-(--duration-fast) ease-standard",
              checked && "translate-x-5",
            )}
          />
        </button>
      </div>
      {help && (
        <p id={`${id}-help`} className="type-body-sm text-text-secondary">
          {help}
        </p>
      )}
    </div>
  );
}
