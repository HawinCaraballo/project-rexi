/** Descarga un archivo que la API devuelve como blob, con el nombre dado. */
export function guardarArchivo(blob: Blob, nombre: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = nombre;
  a.click();
  URL.revokeObjectURL(url);
}

/**
 * Una sola dirección por archivo: el blob queda en caché de la consulta y se reutiliza al volver a abrir.
 * Revocarla al desmontar rompía la imagen al reabrir el diálogo.
 */
const urls = new WeakMap<Blob, string>();
export function urlDe(blob: Blob) {
  let u = urls.get(blob);
  if (!u) urls.set(blob, (u = URL.createObjectURL(blob)));
  return u;
}
