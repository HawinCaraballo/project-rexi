import type { ApiError } from "@/types/api";

/**
 * Errores por campo de un 422 (claves de la API en camelCase) llevados a los nombres de los campos del formulario.
 * Devuelve solo los que el mapa conoce; el primero de cada campo.
 */
export function fieldErrors<C extends string>(error: unknown, map: Record<string, C>): Partial<Record<C, string>> {
  const errors = (error as ApiError | undefined)?.errors;
  const out: Partial<Record<C, string>> = {};
  if (!errors) return out;
  for (const [key, messages] of Object.entries(errors)) {
    const campo = map[key] ?? map[key.charAt(0).toLowerCase() + key.slice(1)];
    if (campo && messages?.[0] && !out[campo]) out[campo] = messages[0];
  }
  return out;
}

export const isApiError = (e: unknown): e is ApiError => typeof e === "object" && e !== null && "status" in e && "title" in e;
