"use client";

import { useEffect, useEffectEvent } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { SinConexion } from "@/components/ui/Estados";
import { horaCorta } from "@/lib/fechas";
import { useAuthStore } from "@/store/authStore";
import { useGateRefresh } from "../hooks/useGate";
import { listaVencida, useCaseta } from "../offline/caseta";
import { esRutaCaseta } from "../offline/rutas";
import { marcarSinConexion, reconectar } from "../offline/sincronizar";

const CADA_LISTA = 15 * 60_000;
const CADA_INTENTO = 15_000;
const CADA_ATASCO = 60_000;

/**
 * Portería sin conexión (E09 › CU-1.09.11): mantiene al día la lista del equipo, nota cuando se cae y cuando vuelve internet,
 * sube solo lo registrado y lo cuenta arriba de cada pantalla de la caseta.
 */
export function AvisoCaseta({ pantalla }: { pantalla: string }) {
  const t = useTranslations("caseta");
  const user = useAuthStore((s) => s.user);
  const { lista, cola, sinConexion, sincronizado, atascado, soloMemoria } = useCaseta();
  const refrescar = useGateRefresh();
  const activo = user?.role === "Guard";
  const complexId = user?.complexId;

  const intentar = useEffectEvent(async () => {
    const venia = useCaseta.getState().sinConexion;
    if ((await reconectar()) && venia) refrescar();
  });

  useEffect(() => {
    if (!activo) return;
    // Quedó algo por subir, por ejemplo si se cerró la página sin internet: primero sube.
    if (!navigator.onLine || useCaseta.getState().cola.some((r) => r.complexId === complexId)) marcarSinConexion();
    const c = useCaseta.getState();
    if (c.sinConexion || c.lista?.complexId !== complexId || Date.now() - new Date(c.lista!.downloadedAt).getTime() > CADA_LISTA) void intentar();
    const seFue = () => marcarSinConexion();
    const volvio = () => void intentar();
    window.addEventListener("offline", seFue);
    window.addEventListener("online", volvio);
    return () => {
      window.removeEventListener("offline", seFue);
      window.removeEventListener("online", volvio);
    };
  }, [activo, complexId]);

  // Con wifi pero sin internet el navegador no avisa: se prueba cada tanto.
  const cada = sinConexion ? CADA_INTENTO : atascado ? CADA_ATASCO : CADA_LISTA;
  useEffect(() => {
    if (!activo) return;
    const id = setInterval(() => void intentar(), cada);
    return () => clearInterval(id);
  }, [activo, cada]);

  if (!activo) return null;
  const pendientes = cola.filter((r) => r.complexId === complexId).length;
  const conLista = !listaVencida(lista) && lista?.complexId === complexId;
  return (
    <>
      {sinConexion && (
        <SinConexion hora={conLista ? horaCorta(lista!.downloadedAt) : null} pendientes={pendientes}>
          {esRutaCaseta(pantalla) ? t("keepGoing") : t("notHere")}
          {pantalla === "/porteria" && ` ${conLista ? t("searchScope") : t("noList")}`}
        </SinConexion>
      )}
      {soloMemoria && pendientes > 0 && <Banner tone="error">{t("memoryOnly")}</Banner>}
      {!sinConexion && atascado && pendientes > 0 && <Banner tone="warning" live>{t("stuck", { total: pendientes })}</Banner>}
      {!sinConexion && sincronizado && (
        <Banner tone="info" live action={<Button size="sm" variant="secondary" onClick={() => useCaseta.setState({ sincronizado: null })}>{t("ok")}</Button>}>
          {t("back", { total: sincronizado.total })}
          {sincronizado.revision > 0 && ` ${t("backReview", { review: sincronizado.revision })}`}
        </Banner>
      )}
    </>
  );
}
