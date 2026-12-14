/**
 * Dirección visual: dos variantes sobre los mismos tokens.
 * A, clara y sobria: barra lateral blanca, tarjetas con borde, mucho aire.
 * B, con marca: barra lateral azul noche, tarjetas con relleno, acentos esmeralda.
 */
export type Variante = "a" | "b";

export const variantes: { value: Variante; nombre: string; descripcion: string }[] = [
  { value: "a", nombre: "A, clara y sobria", descripcion: "Barra lateral blanca, tarjetas con borde y mucho aire." },
  { value: "b", nombre: "B, con marca", descripcion: "Barra lateral azul noche, tarjetas con relleno y acentos esmeralda." },
];

export const esVariante = (v: string): v is Variante => v === "a" || v === "b";

/** Clases por variante. Cada caja lleva un solo tratamiento: borde (A) o relleno (B). */
export const estilo = {
  a: {
    lienzo: "bg-canvas",
    tarjeta: "rounded-lg border-2 border-divider bg-surface",
    lateral: "border-r-2 border-divider bg-surface text-text",
    lateralGrupo: "text-text-tertiary",
    lateralItem: "text-text-secondary hover:bg-surface-hover hover:text-text",
    lateralActivo: "bg-primary-tint text-primary",
    marca: "bg-primary text-on-primary",
    barraSuperior: "border-b-2 border-divider bg-surface",
    heroResidente: "rounded-lg border-2 border-divider bg-surface text-text",
    heroSecundario: "text-text-secondary",
    porteria: "bg-canvas text-text",
    porteriaBarra: "border-b-2 border-divider bg-surface text-text",
  },
  b: {
    lienzo: "bg-surface-subtle",
    tarjeta: "rounded-lg bg-surface",
    lateral: "bg-primary text-on-primary",
    lateralGrupo: "text-on-primary/60",
    lateralItem: "text-on-primary/80 hover:bg-white/10 hover:text-on-primary",
    // Selección solo con relleno (13,3:1 contra el azul noche), peso e ícono lleno. Sin raya de color al lado: es una señal de aspecto de IA.
    lateralActivo: "bg-primary-tint text-primary",
    marca: "bg-secondary-tint text-primary",
    barraSuperior: "bg-surface",
    heroResidente: "rounded-lg bg-primary text-on-primary",
    heroSecundario: "text-on-primary/80",
    porteria: "bg-canvas text-text",
    porteriaBarra: "bg-primary-strong text-on-primary",
  },
} as const;
