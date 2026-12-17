/**
 * Reenvío de /api/v1 a la API (Azure: la API es interna y el navegador llama al mismo origen del sitio,
 * así la cookie de refresco SameSite=Strict funciona y no hay CORS).
 *
 * La dirección sale de la variable de entorno API_INTERNAL_URL **en cada petición**, no al compilar:
 * la define el Bicep en la app web y se puede cambiar sin reconstruir la imagen.
 * En local, con NEXT_PUBLIC_API_URL apuntando directo a la API, esta ruta no se usa.
 */
import type { NextRequest } from "next/server";

// Cabeceras propias de cada salto: no se reenvían.
const SALTO = new Set(["host", "connection", "keep-alive", "transfer-encoding", "upgrade", "proxy-connection", "te", "trailer", "content-length", "accept-encoding"]);
// fetch ya descomprimió la respuesta: el tamaño y la codificación originales no aplican.
const SALTO_RESPUESTA = new Set(["connection", "keep-alive", "transfer-encoding", "content-encoding", "content-length", "set-cookie"]);

async function reenviar(req: NextRequest, { params }: { params: Promise<{ path: string[] }> }) {
  const base = process.env.API_INTERNAL_URL?.replace(/\/+$/, "");
  // Sin cuerpo: el cliente muestra su texto genérico de error del servidor (services/api.ts › toApiError).
  if (!base) {
    console.error("Reenvío /api/v1: falta la variable API_INTERNAL_URL.");
    return new Response(null, { status: 503 });
  }

  const { path } = await params;
  const destino = `${base}/api/v1/${path.map(encodeURIComponent).join("/")}${req.nextUrl.search}`;

  const cabeceras = new Headers();
  req.headers.forEach((valor, nombre) => {
    if (!SALTO.has(nombre.toLowerCase())) cabeceras.set(nombre, valor);
  });
  // X-Forwarded-For y -Proto llegan del ingreso de Container Apps y se conservan: la API toma de ahí la IP
  // del cliente (límite de intentos) y el esquema https. Solo se completan si no vienen.
  if (!cabeceras.has("x-forwarded-proto")) cabeceras.set("x-forwarded-proto", req.nextUrl.protocol.replace(":", ""));
  if (!cabeceras.has("x-forwarded-host")) cabeceras.set("x-forwarded-host", req.headers.get("host") ?? req.nextUrl.host);

  const conCuerpo = req.method !== "GET" && req.method !== "HEAD";
  let respuesta: Response;
  try {
    respuesta = await fetch(destino, {
      method: req.method,
      headers: cabeceras,
      body: conCuerpo ? await req.arrayBuffer() : undefined,
      redirect: "manual",
      cache: "no-store",
    });
  } catch (error) {
    console.error(`Reenvío /api/v1: no se pudo conectar con ${base}.`, error);
    return new Response(null, { status: 502 });
  }

  const salida = new Headers();
  respuesta.headers.forEach((valor, nombre) => {
    if (!SALTO_RESPUESTA.has(nombre.toLowerCase())) salida.set(nombre, valor);
  });
  // Varias cookies (sesión y refresco) llegan en cabeceras Set-Cookie separadas.
  for (const cookie of respuesta.headers.getSetCookie()) salida.append("set-cookie", cookie);

  return new Response(respuesta.body, { status: respuesta.status, statusText: respuesta.statusText, headers: salida });
}

export const GET = reenviar;
export const POST = reenviar;
export const PUT = reenviar;
export const PATCH = reenviar;
export const DELETE = reenviar;
export const HEAD = reenviar;
export const OPTIONS = reenviar;
