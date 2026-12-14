import { Link } from "@/i18n/navigation";
import type { ComponentProps } from "react";
import { buttonClasses, iconSize, type ButtonProps } from "./Button";
import { accionDe } from "./iconos";

/** Enlace con aspecto de botón: navega a otra pantalla (no ejecuta una acción). Mismas variantes y tamaños que Button. */
export function ButtonLink({
  variant,
  size,
  block,
  full,
  icon: Icon,
  className,
  children,
  ...rest
}: ComponentProps<typeof Link> & Pick<ButtonProps, "variant" | "size" | "block" | "full" | "icon">) {
  // Punto 9: un enlace pequeño de fila («Ver», «Revisar», «Editar») lleva el ícono de su acción.
  if (!Icon && size === "sm") Icon = accionDe(children)?.icono;
  return (
    <Link className={buttonClasses({ variant, size, block, full, className })} {...rest}>
      {Icon && <Icon size={iconSize(size)} aria-hidden />}
      {children}
    </Link>
  );
}
