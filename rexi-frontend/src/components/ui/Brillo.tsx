/**
 * Decoración de la tarjeta destacada (CEO, 2026-12-14): una sola por pantalla, sobre azul noche.
 * Luz de un solo tono y anillos en la esquina derecha, grano sutil en todo el fondo.
 *
 * Reglas para usarla sin perder AA:
 * - La tarjeta lleva `relative isolate overflow-hidden` y el texto se queda a la izquierda, sobre el azul liso.
 * - Texto en `text-on-primary` pleno donde la línea pueda llegar a la luz; mídelo en el peor píxel.
 * - En alto contraste de Windows, con «reducir transparencia» y al imprimir desaparece: queda la tarjeta lisa.
 * - Al imprimir, el azul se conserva (`print-color-adjust: exact`): sin eso el navegador quita el fondo y el texto blanco queda sobre papel blanco.
 */
const grano =
  "url(\"data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='160' height='160'%3E%3Cfilter id='n'%3E%3CfeTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2' stitchTiles='stitch'/%3E%3C/filter%3E%3Crect width='100%25' height='100%25' filter='url(%23n)'/%3E%3C/svg%3E\")";

export function Brillo() {
  return (
    <span aria-hidden className="pointer-events-none absolute inset-0 -z-10 forced-colors:hidden print:hidden [@media(prefers-reduced-transparency:reduce)]:hidden">
      <span className="absolute -top-24 -right-24 size-72 rounded-full bg-[radial-gradient(circle,rgb(64_120_230/0.7)_0%,rgb(64_120_230/0.3)_40%,transparent_70%)]" />
      <span className="absolute -top-6 -right-6 size-40 rounded-full border-2 border-white/15" />
      <span className="absolute top-6 right-6 size-24 rounded-full border-2 border-white/10" />
      <span className="absolute -bottom-16 -left-10 size-48 rounded-full bg-[radial-gradient(circle,rgb(64_120_230/0.25)_0%,transparent_70%)]" />
      <span className="absolute inset-0 opacity-[0.12] mix-blend-overlay" style={{ backgroundImage: grano }} />
    </span>
  );
}

/** Clases de la tarjeta que lleva `Brillo`. */
export const conBrillo = "relative isolate overflow-hidden forced-colors:border-2 [print-color-adjust:exact]";
