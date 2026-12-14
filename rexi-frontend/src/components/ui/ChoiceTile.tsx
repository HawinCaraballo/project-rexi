"use client";

import { createElement, useId, type ReactNode } from "react";
import type { Icon } from "@phosphor-icons/react";
import { cx } from "@/lib/format";

/**
 * Opción única en forma de casilla (día, bloque horario, tipo). Es un radio nativo:
 * flechas para moverse, el lector la anuncia como «opción». Elegida = borde y fondo tenue de marca
 * (sin relleno sólido: el primario de la pantalla es el botón de enviar).
 * Con `icon` (punto 5) es una elección de tipo: ícono de 24 px arriba, etiqueta y, si hay, una ayuda corta.
 * El estilo de elegida sale del propio radio (`has-checked`), así sirve también en formularios sin estado.
 */
export function ChoiceTile({
  name,
  value,
  checked,
  defaultChecked,
  disabled,
  onChange,
  label,
  icon,
  help,
  children,
}: {
  name: string;
  value: string;
  checked?: boolean;
  defaultChecked?: boolean;
  disabled?: boolean;
  onChange?: () => void;
  /** Nombre accesible completo, como «Dom 13 de Dic» o «15:00 a 18:00, ocupado». */
  label: string;
  icon?: Icon;
  /** Ayuda corta bajo la etiqueta; el lector la lee como descripción. */
  help?: string;
  children?: ReactNode;
}) {
  const id = useId();
  return (
    <label
      className={cx(
        "relative flex min-h-target cursor-pointer flex-col rounded-md border-2 type-label has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-solid has-focus-visible:outline-focus",
        icon ? "items-start justify-start gap-2 p-4" : "items-center justify-center px-2 py-2",
        "border-border-control bg-surface hover:bg-surface-hover active:bg-primary-tint",
        "has-checked:border-primary has-checked:bg-primary-tint has-checked:text-primary has-checked:hover:border-primary-strong has-checked:hover:text-primary-strong",
        disabled && "cursor-not-allowed border-divider bg-surface-subtle text-text-tertiary hover:bg-surface-hover active:bg-surface-subtle",
      )}
    >
      <input
        type="radio"
        name={name}
        value={value}
        checked={checked}
        defaultChecked={defaultChecked}
        disabled={disabled}
        onChange={onChange}
        aria-label={label}
        aria-describedby={help ? `${id}-ayuda` : undefined}
        className="sr-only"
      />
      {icon && createElement(icon, { size: 24, "aria-hidden": true, className: "shrink-0" })}
      {children ?? <span>{label}</span>}
      {help && (
        <span id={`${id}-ayuda`} className="type-body-sm font-normal text-text-secondary">
          {help}
        </span>
      )}
    </label>
  );
}
