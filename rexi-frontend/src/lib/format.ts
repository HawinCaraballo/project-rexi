const cop = new Intl.NumberFormat("es-CO", {
  style: "currency",
  currency: "COP",
  maximumFractionDigits: 0,
});

/** Pesos colombianos sin decimales: $ 1.450.000 */
export function formatCOP(value: number): string {
  return cop.format(value).replace(/ /g, " ");
}

export function cx(...parts: Array<string | false | null | undefined>): string {
  return parts.filter(Boolean).join(" ");
}

const pct = new Intl.NumberFormat("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 4 });

/** Porcentaje con hasta 4 decimales, como se escriben los coeficientes: 2,8125 % */
export function formatPct(value: number): string {
  return `${pct.format(value)} %`;
}

/** Para buscar sin que importen tildes ni mayúsculas: «Monteria» encuentra «Montería». */
export function sinTildes(texto: string): string {
  return texto.toLowerCase().normalize("NFD").replace(/\p{M}/gu, "");
}
