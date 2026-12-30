"use client";

import { useEffect, useEffectEvent, useRef, useState, type ComponentType, type ReactNode } from "react";
import { useOffline } from "next/offline";
import { useTranslations } from "next-intl";
import { Toast } from "@/components/ui/Toast";
import { routing } from "@/i18n/routing";
import { useAuthStore } from "@/store/authStore";
import { useCaseta } from "../offline/caseta";
import { esRutaCaseta, type RutaCaseta } from "../offline/rutas";
import { marcarSinConexion } from "../offline/sincronizar";

const idioma = new RegExp(`^/(${routing.locales.join("|")})(?=/|$)`);

/**
 * Cambiar de pantalla le pide la siguiente al servidor, y sin internet el navegador saca al vigilante de Rexi.
 * Aquí, sin conexión, Buscar, En el conjunto y Bitácora se abren desde el equipo (ya cargadas) y los demás enlaces avisan que necesitan internet.
 */
export function SigueSinConexion({ actual, children }: { actual: string; children: ReactNode }) {
  const t = useTranslations("caseta");
  const activo = useAuthStore((s) => s.user?.role === "Guard");
  const sinRed = useOffline();
  const [Pantalla, setPantalla] = useState<ComponentType<{ ruta: RutaCaseta }> | null>(null);
  const [local, setLocal] = useState<RutaCaseta | null>(null);
  const [aviso, setAviso] = useState("");
  const ultimo = useRef<{ ruta: string; cuando: number } | null>(null);

  function abrir(ruta: string) {
    if (!esRutaCaseta(ruta) || !Pantalla) return setAviso(t("linkNeedsNet"));
    setAviso("");
    setLocal(ruta === actual ? null : ruta);
    window.scrollTo(0, 0);
  }

  const alHacerClic = useEffectEvent((e: MouseEvent) => {
    const a = (e.target as Element | null)?.closest?.("a[href]") as HTMLAnchorElement | null;
    if (!a || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey || a.target === "_blank" || a.origin !== window.location.origin) return;
    const ruta = a.pathname.replace(idioma, "") || "/";
    ultimo.current = { ruta, cuando: Date.now() };
    // En línea navega Next, salvo si la dirección ya es esa y lo que se ve es la pantalla local.
    if (!useCaseta.getState().sinConexion && !(local && ruta === actual)) return;
    e.preventDefault();
    e.stopPropagation();
    abrir(ruta);
  });

  useEffect(() => {
    if (!activo) return;
    void import("./PantallaCaseta").then((m) => setPantalla(() => m.PantallaCaseta)).catch(() => undefined);
    const f = (e: MouseEvent) => alHacerClic(e);
    window.addEventListener("click", f, true);
    return () => {
      window.removeEventListener("click", f, true);
      // Next deja oculta la pantalla anterior: al volver a ella, muestra la suya.
      setLocal(null);
    };
  }, [activo]);

  // Con wifi pero sin internet, el primer aviso es la navegación que falló: se abre desde el equipo.
  const alCaerse = useEffectEvent(() => {
    marcarSinConexion();
    const u = ultimo.current;
    if (u && Date.now() - u.cuando < 10_000) abrir(u.ruta);
  });
  useEffect(() => {
    if (activo && sinRed) alCaerse();
  }, [activo, sinRed]);

  // El enlace enfocado se reemplazó con la pantalla: el foco sigue en el menú, sobre la pantalla abierta.
  const antes = useRef(local);
  useEffect(() => {
    if (antes.current === local) return;
    antes.current = local;
    [...document.querySelectorAll<HTMLElement>('nav a[aria-current="page"]')].find((x) => x.offsetParent)?.focus({ preventScroll: true });
  }, [local]);

  return (
    <>
      {local && Pantalla ? <Pantalla key={local} ruta={local} /> : children}
      <Toast open={Boolean(aviso)} tone="info" message={aviso} onClose={() => setAviso("")} />
    </>
  );
}
