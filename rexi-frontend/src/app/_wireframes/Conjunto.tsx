"use client";

import { Buildings, CaretUpDown } from "@phosphor-icons/react";
import { conjunto } from "@/data";
import { cx } from "@/lib/format";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useActiveComplexId, useMyComplexes } from "@/modules/residential/hooks/useResidential";
import { useAuthStore } from "@/store/authStore";
import { deTurno } from "@/app/[locale]/administradora/porteria/datos";

const corto = (nombre: string) => nombre.replace("Conjunto Residencial ", "");

/**
 * Nombre del conjunto en la cabecera. En la demo, el de los datos de ejemplo. Con la API: la administradora ve su
 * conjunto activo (el que eligió en «Mis conjuntos»); residente y portería, el de su perfil. Sin sesión, vacío.
 */
function useNombreConjunto(administradora: boolean): string {
  const user = useAuthStore((s) => s.user);
  const conLista = !USE_DEMO_DATA && administradora && Boolean(user);
  const { id } = useActiveComplexId(conLista);
  const lista = useMyComplexes(conLista);
  if (USE_DEMO_DATA) return corto(conjunto.nombre);
  const nombre = (conLista ? lista.data?.find((c) => c.id === id)?.name : undefined) ?? user?.complexName;
  return nombre ? corto(nombre) : "";
}

/** Selector de conjunto de la administradora. */
export function SelectorConjunto() {
  const nombre = useNombreConjunto(true);
  if (!nombre) return null;
  return (
    <button type="button" className="inline-flex min-h-target min-w-0 items-center gap-2 rounded-md px-2 type-label hover:bg-surface-hover">
      <Buildings size={20} aria-hidden className="shrink-0 text-text-secondary" />
      <span className="truncate">{nombre}</span>
      <CaretUpDown size={16} aria-hidden className="shrink-0 text-text-tertiary" />
    </button>
  );
}

/** El conjunto en la cabecera del residente y de las pantallas de acceso. */
export function NombreConjunto({ className }: { className?: string }) {
  const nombre = useNombreConjunto(false);
  return nombre ? <span className={className}>{nombre}</span> : null;
}

/** F9: en portería el encabezado nombra al vigilante de turno y el conjunto. Con la API, quien inició sesión. */
export function TurnoPorteria() {
  const user = useAuthStore((s) => s.user);
  const nombre = useNombreConjunto(false);
  const vigilante = (USE_DEMO_DATA ? deTurno.nombre : (user?.fullName ?? "")).split(" ").slice(0, 2).join(" ");
  if (!vigilante && !nombre) return null;
  return (
    <p className="flex min-w-0 items-center gap-3 type-body-sm">
      {vigilante && <span className="font-medium whitespace-nowrap">{vigilante}</span>}
      {/* Hasta 1280 el conjunto cede su lugar al avatar: quien atiende la portería ya sabe en cuál está. */}
      {vigilante && nombre && <span aria-hidden className="hidden h-4 w-0.5 bg-on-primary/40 desktop:block" />}
      {nombre && <span className={cx("truncate text-on-primary/80", vigilante && "hidden desktop:block")}>{nombre}</span>}
    </p>
  );
}
