"use client";

import { useEffect, useId, useRef, useState, type KeyboardEvent } from "react";
import * as D from "@radix-ui/react-dialog";
import { Buildings, CaretUpDown, Check, MagnifyingGlass } from "@phosphor-icons/react";
import { useLocale, useTranslations } from "next-intl";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { controlClass } from "@/components/ui/Field";
import { conjunto } from "@/data";
import { getPathname } from "@/i18n/navigation";
import type { Locale } from "@/i18n/routing";
import { USE_DEMO_DATA } from "@/lib/constants";
import { cx, sinTildes } from "@/lib/format";
import { useActiveComplexId, useMyComplexes } from "@/modules/residential/hooks/useResidential";
import { useComplexStore } from "@/store/complexStore";
import { misConjuntos } from "@/app/[locale]/administradora/conjuntos/datos";
import { useNombreConjunto } from "./Conjunto";

type Opcion = { id: string; nombre: string; ciudad: string };

/** Los conjuntos que administra y el activo. En la demo, los tres de ejemplo. */
function useOpciones() {
  const lista = useMyComplexes(!USE_DEMO_DATA);
  const { id } = useActiveComplexId(!USE_DEMO_DATA);
  const elegido = useComplexStore((s) => s.activeComplexId);
  if (USE_DEMO_DATA) {
    const activo = misConjuntos.some((c) => c.id === elegido) ? elegido : conjunto.id;
    return { opciones: misConjuntos as Opcion[], activo, cargando: false, error: false, reintentar: () => undefined };
  }
  return {
    opciones: (lista.data ?? []).map((c): Opcion => ({ id: c.id, nombre: c.name, ciudad: c.city })),
    activo: id,
    cargando: lista.isPending,
    error: lista.isError,
    reintentar: () => void lista.refetch(),
  };
}

/**
 * Selector de conjunto de la administradora (CEO, 2026-12-29): abre la lista de sus conjuntos con buscador, porque
 * puede crecer. `seccion` es la sección en la que está: al cambiar se queda en ella, pero sale de los detalles y
 * formularios, que son del conjunto anterior.
 */
export function SelectorConjunto({ seccion }: { seccion: string }) {
  const t = useTranslations("shell");
  const nombre = useNombreConjunto(true);
  const [abierto, setAbierto] = useState(false);
  if (!nombre) return null;
  return (
    // No es modal: la página sigue a la vista. Radix cierra con Esc o tocando afuera y devuelve el foco al botón.
    <D.Root modal={false} open={abierto} onOpenChange={setAbierto}>
      <div className="relative min-w-0">
        <D.Trigger className="inline-flex min-h-target max-w-full min-w-0 items-center gap-2 rounded-md px-2 type-label hover:bg-surface-hover data-[state=open]:bg-surface-hover">
          <Buildings size={20} aria-hidden className="shrink-0 text-text-secondary" />
          <span className="truncate">{nombre}</span>
          <span className="sr-only">: {t("changeComplex")}</span>
          <CaretUpDown size={16} aria-hidden className="shrink-0 text-text-tertiary" />
        </D.Trigger>
        <D.Content
          aria-describedby={undefined}
          className="fixed inset-x-4 top-18 z-(--z-overlay) flex max-h-[calc(100dvh-5.5rem)] flex-col rounded-lg border-2 border-divider bg-surface text-text shadow-floating focus:outline-none tablet:absolute tablet:inset-x-auto tablet:top-full tablet:left-0 tablet:mt-2 tablet:w-90"
        >
          <D.Title className="sr-only">{t("changeComplex")}</D.Title>
          <Lista seccion={seccion} cerrar={() => setAbierto(false)} />
        </D.Content>
      </div>
    </D.Root>
  );
}

/** Buscador y lista (patrón ARIA combobox): se escribe para filtrar, flechas para recorrer, Enter elige. */
function Lista({ seccion, cerrar }: { seccion: string; cerrar: () => void }) {
  const t = useTranslations("shell");
  const locale = useLocale() as Locale;
  const id = useId();
  const { opciones, activo, cargando, error, reintentar } = useOpciones();
  const elegir = useComplexStore((s) => s.setActiveComplex);
  const [texto, setTexto] = useState("");
  // Sin moverse, queda marcado el conjunto activo; al escribir, el primer resultado.
  const [marcado, setMarcado] = useState<string | null>(null);
  const lista = useRef<HTMLUListElement>(null);

  const q = sinTildes(texto.trim());
  const visibles = q ? opciones.filter((c) => sinTildes(`${c.nombre} ${c.ciudad}`).includes(q)) : opciones;
  const actual = Math.max(0, visibles.findIndex((c) => c.id === (marcado ?? activo)));
  const idMarcado = visibles[actual]?.id;

  useEffect(() => {
    if (idMarcado) lista.current?.querySelector(`[data-id="${idMarcado}"]`)?.scrollIntoView({ block: "nearest" });
  }, [idMarcado]);

  function cambiar(c: Opcion) {
    cerrar();
    if (c.id === activo) return;
    elegir(c.id);
    // Recarga completa: nada del conjunto anterior (filas marcadas, borradores, datos en memoria) pasa al nuevo.
    window.location.assign(getPathname({ href: seccion, locale }));
  }

  function tecla(e: KeyboardEvent<HTMLInputElement>) {
    const n = visibles.length;
    if (!n) return;
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      e.preventDefault();
      setMarcado(visibles[(actual + (e.key === "ArrowDown" ? 1 : -1) + n) % n].id);
    } else if (e.key === "Enter") {
      e.preventDefault();
      cambiar(visibles[actual]);
    }
  }

  return (
    <>
      <div className="relative p-2">
        <MagnifyingGlass size={20} aria-hidden className="pointer-events-none absolute top-1/2 left-5 -translate-y-1/2 text-text-tertiary" />
        <input
          type="text"
          role="combobox"
          aria-label={t("searchComplex")}
          aria-expanded={visibles.length > 0}
          aria-controls={`${id}-lista`}
          aria-autocomplete="list"
          aria-activedescendant={idMarcado ? `${id}-${idMarcado}` : undefined}
          autoComplete="off"
          placeholder={t("searchComplex")}
          value={texto}
          onChange={(e) => {
            const nuevo = e.target.value;
            setTexto(nuevo);
            const n = sinTildes(nuevo.trim());
            setMarcado(n ? (opciones.find((c) => sinTildes(`${c.nombre} ${c.ciudad}`).includes(n))?.id ?? null) : null);
          }}
          onKeyDown={tecla}
          className={cx(controlClass(undefined), "h-control-md pl-10")}
        />
      </div>
      <p aria-live="polite" className={cx("type-body-sm text-text-secondary", !cargando && !error && visibles.length > 0 ? "sr-only" : "px-4 pt-1 pb-3")}>
        {cargando ? t("loadingComplexes") : error ? t("complexesError") : visibles.length === 0 ? t("noComplexes") : q ? t("complexesFound", { n: visibles.length }) : ""}
      </p>
      {error && (
        <div className="px-4 pb-3">
          <Button size="sm" variant="secondary" onClick={reintentar}>
            {t("retry")}
          </Button>
        </div>
      )}
      {visibles.length > 0 && (
        <ul id={`${id}-lista`} ref={lista} role="listbox" aria-label={t("myComplexes")} className="max-h-80 min-h-0 overflow-y-auto px-2 pb-2">
          {visibles.map((c) => (
            <li
              key={c.id}
              id={`${id}-${c.id}`}
              data-id={c.id}
              role="option"
              aria-selected={c.id === activo}
              onMouseDown={(e) => e.preventDefault()}
              onMouseMove={() => setMarcado(c.id)}
              onClick={() => cambiar(c)}
              className={cx("flex min-h-14 cursor-pointer items-center gap-3 rounded-sm px-2 py-2", c.id === idMarcado && "bg-surface-hover")}
            >
              <span className="flex min-w-0 flex-1 flex-col">
                <span className={cx("type-body-sm break-words", c.id === activo ? "font-semibold" : "font-medium")}>{c.nombre}</span>
                <span className="type-caption text-text-secondary">{c.ciudad}</span>
              </span>
              {c.id === activo && <Check size={20} aria-hidden className="shrink-0 text-primary" />}
            </li>
          ))}
        </ul>
      )}
      <div className="border-t-2 border-divider p-2" onClick={cerrar}>
        <ButtonLink href="/administradora/conjuntos" size="sm" variant="ghost" block>
          {t("allComplexes")}
        </ButtonLink>
      </div>
    </>
  );
}
