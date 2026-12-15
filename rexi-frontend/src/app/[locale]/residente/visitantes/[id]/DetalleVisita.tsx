"use client";

import { useSyncExternalStore, type ReactNode } from "react";
import { Skeleton } from "@/components/ui/DataTable";
import { useDemo } from "@/lib/demo/store";
import { QrVisita } from "./QrVisita";
import { USE_DEMO_DATA } from "@/lib/constants";
import { DetalleVisitaApi } from "./DetalleVisitaApi";

const sinSuscripcion = () => () => {};

/**
 * Busca la visita en el almacén de la demo: así aparecen las que el residente acaba de crear.
 * Antes de hidratar el almacén aún no está leído; se muestra el esqueleto en vez de «no existe».
 */
export function DetalleVisita({
  id,
  estado,
  nuevo,
  titulo,
  noExiste,
  otro,
}: {
  id: string;
  estado: string;
  nuevo: boolean;
  titulo: ReactNode;
  noExiste: ReactNode;
  /** Escenarios «Error» y «Cargando» de la barra de estados: los arma el servidor. */
  otro?: ReactNode;
}) {
  if (!USE_DEMO_DATA) return <DetalleVisitaApi id={id} nuevo={nuevo} titulo={titulo} noExiste={noExiste} />;
  return <DetalleVisitaDemo id={id} estado={estado} nuevo={nuevo} titulo={titulo} noExiste={noExiste} otro={otro} />;
}

function DetalleVisitaDemo({
  id,
  estado,
  nuevo,
  titulo,
  noExiste,
  otro,
}: {
  id: string;
  estado: string;
  nuevo: boolean;
  titulo: ReactNode;
  noExiste: ReactNode;
  otro?: ReactNode;
}) {
  const { visitas } = useDemo();
  const hidratado = useSyncExternalStore(sinSuscripcion, () => true, () => false);
  // E8: un enlace viejo o un id inválido muestra «Esta visita ya no existe», no el 404 genérico.
  const visita = estado === "no-existe" ? undefined : visitas.find((v) => v.id === id);

  if (!visita && estado !== "no-existe" && !hidratado)
    return (
      <div aria-busy="true" className="flex flex-col items-center gap-4 rounded-lg bg-surface shadow-card p-card">
        <span className="sr-only">Cargando la visita</span>
        <Skeleton className="size-56" />
        <Skeleton className="h-6 w-32" />
      </div>
    );
  if (!visita) return noExiste;
  return (
    <>
      {titulo}
      {otro ?? <QrVisita key={estado} visita={visita} nuevo={nuevo} fallar={estado === "error-accion"} />}
    </>
  );
}
