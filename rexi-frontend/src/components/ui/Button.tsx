import type { ButtonHTMLAttributes, ReactNode } from "react";
import { CircleNotch } from "@phosphor-icons/react/ssr";
import { cx } from "@/lib/format";
import { accionDe } from "./iconos";

type Variant = "primary" | "secondary" | "ghost" | "danger" | "danger-outline" | "danger-ghost" | "inverse" | "inverse-quiet";
type Size = "sm" | "md" | "lg";

/* hover: solo aplica con puntero (Tailwind v4 usa @media (hover: hover)); active: presionado en táctil y mouse. */
// Los rellenos llevan borde transparente: en alto contraste de Windows el sistema lo pinta y el botón conserva su forma.
const variants: Record<Variant, string> = {
  primary: "border-2 border-transparent bg-primary text-on-primary hover:bg-primary-strong active:bg-primary-strong",
  secondary: "border-2 border-border-control bg-surface text-primary hover:bg-surface-hover active:bg-primary-tint",
  ghost: "text-primary hover:bg-surface-hover active:bg-primary-tint",
  /** Acción destructiva principal (confirmar anular, eliminar): rellena, para que pese más que Cancelar. */
  danger: "border-2 border-transparent bg-danger text-white hover:bg-on-danger-tint active:bg-on-danger-tint",
  /** Acción destructiva que abre una confirmación: solo borde. */
  "danger-outline": "border-2 border-danger bg-surface text-danger hover:bg-danger-tint active:bg-danger-tint",
  /** Acción de fila que borra o cancela (punto 9): discreta, pero en rojo. */
  "danger-ghost": "text-danger hover:bg-danger-tint active:bg-danger-tint",
  /** Sobre superficies de color (resultado de portería, avisos oscuros). */
  inverse: "border-2 border-transparent bg-white text-text hover:bg-surface-hover active:bg-primary-tint",
  /** Acción secundaria sobre superficies de color: texto blanco subrayado, sin relleno. */
  "inverse-quiet": "text-white underline underline-offset-4 hover:bg-white/10 active:bg-white/20",
};

/**
 * sm 36 px (acciones en tablas; el área táctil crece a 44 × 44 con un pseudo-elemento),
 * md 44 px (por defecto), lg 56 px (portería, uso con prisa).
 */
const sizes: Record<Size, { h: string; pad: string; text: string; icon: number; square: string }> = {
  sm: { h: "h-control-sm", pad: "px-3", text: "type-label", icon: 16, square: "w-control-sm" },
  md: { h: "h-control-md", pad: "px-4", text: "type-label", icon: 20, square: "w-control-md" },
  lg: { h: "h-control-lg", pad: "px-6", text: "type-button-lg", icon: 24, square: "w-control-lg" },
};

export type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: Variant;
  size?: Size;
  /** Ícono de Phosphor (componente): el botón le da el tamaño. */
  icon?: React.ComponentType<{ size?: number; "aria-hidden"?: boolean }>;
  /** Solo ícono: exige `label` como nombre accesible. */
  iconOnly?: boolean;
  label?: string;
  loading?: boolean;
  /** Lo que anuncia el lector mientras carga («Guardando»). Por defecto, «Cargando». */
  loadingLabel?: string;
  /** A todo el ancho en celular; ancho natural desde tablet. */
  block?: boolean;
  /** A todo el ancho en todos los tamaños (por ejemplo, dentro del resultado de portería). */
  full?: boolean;
  children?: ReactNode;
};

/** Clases del botón, para reutilizarlas en enlaces con aspecto de botón (ButtonLink). */
export function buttonClasses({
  variant = "primary",
  size = "md",
  iconOnly,
  block,
  full,
  className,
}: Pick<ButtonProps, "variant" | "size" | "iconOnly" | "block" | "full" | "className">) {
  const s = sizes[size];
  return cx(
    "relative inline-flex shrink-0 items-center justify-center gap-2 rounded-md font-semibold select-none",
    // Presionado: además del tinte, el botón se hunde un 2 %. En táctil (sin hover) es la única señal de que tomó el toque.
    "transition-[background-color,border-color,color,scale] duration-(--duration-fast) ease-standard active:scale-98 aria-disabled:active:scale-100",
    "disabled:cursor-not-allowed disabled:opacity-(--opacity-disabled) aria-disabled:cursor-not-allowed",
    variants[variant],
    s.h,
    s.text,
    iconOnly ? s.square : s.pad,
    size === "sm" && "before:absolute before:-inset-y-1 before:content-['']",
    size === "sm" && (iconOnly ? "before:-inset-x-1" : "before:inset-x-0"),
    block && "w-full self-stretch tablet:w-auto tablet:self-start",
    full && "w-full",
    className,
  );
}

export const iconSize = (size: Size = "md") => sizes[size].icon;

export function Button({
  variant = "primary",
  size = "md",
  icon: Icon,
  iconOnly,
  label,
  loading,
  loadingLabel = "Cargando",
  block,
  full,
  className,
  children,
  disabled,
  type = "button",
  onClick,
  ...rest
}: ButtonProps) {
  const s = sizes[size];
  // Punto 9: en acciones pequeñas (filas), el ícono y el rojo salen de la acción («Editar», «Cancelar»…).
  const auto = size === "sm" && !Icon && !iconOnly ? accionDe(children) : undefined;
  if (auto) {
    Icon = auto.icono;
    if (auto.destructiva && variant === "ghost") variant = "danger-ghost";
  }
  const glyph = loading ? (
    // W1: el giro aparece solo si tarda más de 300 ms, para que una respuesta rápida no parpadee.
    <span aria-hidden className="inline-flex animate-[appear-late_300ms_steps(1,end)_both]">
      <CircleNotch size={s.icon} className="animate-spin" />
    </span>
  ) : Icon ? (
    <Icon size={s.icon} aria-hidden />
  ) : null;
  // Cargando no usa `disabled`: el botón conserva el foco y el lector anuncia el cambio en la región de al lado.
  return (
    <>
      <button
        type={loading ? "button" : type}
        aria-label={iconOnly ? label : undefined}
        aria-disabled={loading || undefined}
        disabled={disabled}
        onClick={loading ? (e) => e.preventDefault() : onClick}
        className={buttonClasses({ variant, size, iconOnly, block, full, className })}
        {...rest}
      >
        {glyph}
        {!iconOnly && children}
      </button>
      {/* w-px!: los grupos que estiran a sus hijos ([&>*]:w-full) no deben ensancharla. */}
      <span role="status" className="sr-only w-px!">
        {loading ? loadingLabel : ""}
      </span>
    </>
  );
}
