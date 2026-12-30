/** Pantallas que siguen funcionando con lo guardado en el equipo. «Más» es el camino a la Bitácora en celular. */
export const RUTAS_CASETA = ["/porteria", "/porteria/adentro", "/porteria/bitacora", "/porteria/mas"] as const;
export type RutaCaseta = (typeof RUTAS_CASETA)[number];

export const esRutaCaseta = (ruta: string): ruta is RutaCaseta => (RUTAS_CASETA as readonly string[]).includes(ruta);
