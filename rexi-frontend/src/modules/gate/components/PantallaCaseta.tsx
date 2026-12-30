"use client";

import { useTranslations } from "next-intl";
import { ListaDestinos } from "@/app/_wireframes/ListaDestinos";
import { Marco, PageTitle, masPorteria } from "@/app/_wireframes/Shell";
import { Avisos } from "@/app/[locale]/porteria/Avisos";
import { BuscarApi, ResumenTurnoApi } from "@/app/[locale]/porteria/BuscarApi";
import { AdentroApi } from "@/app/[locale]/porteria/adentro/AdentroApi";
import { BitacoraApi } from "@/app/[locale]/porteria/bitacora/BitacoraApi";
import { DescripcionTurno } from "@/app/[locale]/porteria/bitacora/DescripcionTurno";
import type { RutaCaseta } from "../offline/rutas";

/** Las pantallas que siguen sin internet, armadas en el equipo: las mismas de sus rutas, sin pedirlas al servidor. */
export function PantallaCaseta({ ruta }: { ruta: RutaCaseta }) {
  const t = useTranslations("nav");
  return (
    <Marco surface="porteria" current={ruta}>
      {ruta === "/porteria" && (
        <>
          <h1 className="sr-only">Buscar en portería</h1>
          <BuscarApi />
          <Avisos />
          <ResumenTurnoApi />
        </>
      )}
      {ruta === "/porteria/adentro" && (
        <>
          <PageTitle title="En el conjunto ahora" description="Para el cambio de turno: quién está adentro y qué visitas vencieron." />
          <AdentroApi />
        </>
      )}
      {ruta === "/porteria/bitacora" && (
        <>
          <PageTitle title="Bitácora del turno" description={<DescripcionTurno />} />
          <BitacoraApi />
        </>
      )}
      {ruta === "/porteria/mas" && (
        <>
          <PageTitle title={t("more")} />
          <ListaDestinos destinos={masPorteria.map((d) => ({ ...d, label: t(d.label) }))} />
        </>
      )}
    </Marco>
  );
}
