"use client";

import { useState } from "react";
import { Link } from "@/i18n/navigation";
import { CheckCircle, FileXls, PencilSimple, Plus } from "@phosphor-icons/react";
import { conjunto, torres, unidades, type Unidad } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { TiempoAgotado } from "@/components/ui/Estados";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Combobox } from "@/components/ui/Combobox";
import { formatCOP, formatPct } from "@/lib/format";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { cuadra } from "./importacion";
import { ButtonGroup } from "@/components/ui/ButtonGroup";

const POR_PAGINA = 20;

/** Supuesto: con cuota fija el coeficiente es opcional; estas unidades del ejemplo no lo traen. */
const SIN_COEFICIENTE = new Set(["B-501", "B-502", "B-503", "B-504"]);
/** Supuesto: filas que la última importación dejó con error y siguen sin cargar. */
const FILAS_PENDIENTES = 3;

const columnas = (fija: boolean): Column<Unidad>[] => [
  { key: "unidad", header: "Unidad", mobile: "title", render: (u) => u.id },
  { key: "piso", header: "Piso", numeric: true, mobile: "hidden", render: (u) => u.piso },
  { key: "area", header: "Área", numeric: true, render: (u) => `${u.areaM2} m²` },
  {
    key: "coef",
    header: "Coeficiente",
    numeric: true,
    render: (u) => (fija && SIN_COEFICIENTE.has(u.id) ? <span className="text-text-tertiary">Sin coeficiente</span> : formatPct(u.coeficiente)),
  },
  { key: "parq", header: "Parqueaderos", render: (u) => (u.parqueaderos.length ? u.parqueaderos.join(", ") : "Ninguno") },
  { key: "dep", header: "Depósito", render: (u) => u.deposito ?? "Ninguno" },
];

export function Estructura({ estado, nuevo, guardada }: { estado: string; nuevo: boolean; guardada?: string }) {
  const [torre, setTorre] = useState("todas");
  const [pag, setPag] = useState(1);

  /* Escenario «descuadre»: un coeficiente quedó mal en la última importación (Supuesto del wireframe). */
  const lista = estado === "vacio" ? [] : estado === "descuadre" ? unidades.map((u) => (u.id === "A-102" ? { ...u, coeficiente: u.coeficiente - 0.2 } : u)) : unidades;
  const suma = lista.reduce((s, u) => s + u.coeficiente + u.coeficienteParqueadero + u.coeficienteDeposito, 0);
  const filtradas = torre === "todas" ? lista : lista.filter((u) => u.torreId === torre);
  const corto = conjunto.nombre.replace("Conjunto Residencial ", "");
  const conDatos = lista.length > 0 && estado !== "error" && estado !== "tiempo-agotado";
  const fija = estado === "cuota-fija";
  const sinPresupuesto = estado === "sin-presupuesto";

  const importar = (
    <ButtonLink href="/administradora/estructura/importar" icon={FileXls} block>
      Importar desde Excel
    </ButtonLink>
  );
  const agregar = (texto: string) => (
    <ButtonLink href="/administradora/estructura/unidad" variant="ghost" icon={Plus} block>
      {texto}
    </ButtonLink>
  );

  return (
    <>
      <PageTitle
        title="Estructura"
        description={`Torres y unidades de ${corto}, con su coeficiente y sus parqueaderos.`}
        aside={
          conDatos && estado !== "cargando" ? (
            <ButtonGroup align="end">
              {importar}
              {agregar("Agregar unidad")}
            </ButtonGroup>
          ) : undefined
        }
      />

      {nuevo && (
        <p className="flex items-center gap-2 type-body" role="status">
          <CheckCircle size={24} aria-hidden className="text-secondary" />
          Conjunto creado. Ahora carga sus torres y unidades.
        </p>
      )}
      {guardada && (
        <p className="flex items-center gap-2 type-body" role="status">
          <CheckCircle size={24} aria-hidden className="text-secondary" />
          {guardada === "datos" ? "Datos del conjunto guardados." : `Unidad ${guardada} guardada.`}
        </p>
      )}

      {estado === "tiempo-agotado" ? (
        <TiempoAgotado reintentar="/administradora/estructura" />
      ) : estado === "error" ? (
        <Banner tone="error" action={<ButtonLink href="/administradora/estructura" size="sm" variant="secondary">Reintentar</ButtonLink>}>
          No se pudo cargar la estructura. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <>
          {estado === "cargando" ? (
            <Panel>
              <div aria-busy="true" className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
                <span className="sr-only">Cargando la estructura</span>
                {[0, 1, 2, 3].map((i) => (
                  <Skeleton key={i} className="h-12 w-32" />
                ))}
              </div>
            </Panel>
          ) : (
            lista.length > 0 && (
              <Panel>
                <dl className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,9rem),1fr))] gap-6 tablet:grid-cols-4">
                  <Datum label="Torres" numeric>{torres.length}</Datum>
                  <Datum label="Unidades" numeric>{lista.length}</Datum>
                  {/* Con cuota fija no se suman coeficientes: lo que cuenta es el valor de la cuota. */}
                  {fija ? <Datum label="Cuota">Fija</Datum> : <Datum label="Suma de coeficientes" numeric>{formatPct(suma)}</Datum>}
                  <div className="flex flex-col gap-1">
                    <dt className="type-caption text-text-tertiary">{fija ? "Cuota mensual" : "Presupuesto anual"}</dt>
                    {/* «Editar» conserva el área táctil de 44 px con margen negativo, sin hacer más alta la fila. */}
                    <dd className="flex flex-wrap items-center gap-x-2 type-body">
                      {/* Supuesto: valor de ejemplo de la cuota fija. */}
                      <span className={sinPresupuesto ? "font-medium text-danger" : "tabular-nums"}>{sinPresupuesto ? "Sin definir" : fija ? formatCOP(560_000) : formatCOP(conjunto.presupuestoAnual)}</span>
                      <Link href="/administradora/conjuntos/datos" className="-my-2.5 inline-flex min-h-target items-center rounded-sm type-label text-primary underline underline-offset-4 hover:text-primary-strong">
                        {sinPresupuesto ? "Definir" : "Editar"} <span className="sr-only">{fija ? "cuota mensual" : "presupuesto anual"}</span>
                      </Link>
                    </dd>
                  </div>
                </dl>
              </Panel>
            )
          )}

          {sinPresupuesto && (
            <Banner tone="warning" action={<ButtonLink href="/administradora/conjuntos/datos" size="sm" variant="secondary">Definir presupuesto</ButtonLink>}>
              Falta el presupuesto anual. Sin él no se pueden generar cuotas por coeficiente.
            </Banner>
          )}

          {estado === "pendientes" && (
            <Banner tone="warning" action={<ButtonLink href="/administradora/estructura/importar" size="sm" variant="secondary">Corregir filas</ButtonLink>}>
              {FILAS_PENDIENTES} filas de la última importación quedaron sin cargar.
            </Banner>
          )}

          {lista.length > 0 && !fija && !cuadra(suma) && (
            <Banner tone="warning" action={<ButtonLink href="/administradora/estructura/importar?archivo=reimportacion" size="sm" variant="secondary">Importar corrección</ButtonLink>}>
              Los coeficientes suman {formatPct(suma)}. Puedes seguir trabajando, pero no generar cuotas hasta que sumen 100 %.
            </Banner>
          )}

          {lista.length > 0 && (
            // Torres con buscador: un conjunto puede tener muchas y los botones no caben (CEO, 2026-12-14).
            <Combobox
              label="Torre"
              className="tablet:w-filter"
              placeholder="Escribe la torre"
              value={torre}
              onChange={(v) => {
                setTorre(v);
                setPag(1);
              }}
              options={[{ value: "todas", label: "Todas" }, ...torres.map((t) => ({ value: t.id, label: t.nombre }))]}
            />
          )}

          <div className="flex flex-col gap-4">
            <DataTable
              caption={`Unidades de ${corto}`}
              columns={columnas(fija)}
              rows={pagina(filtradas, pag, POR_PAGINA)}
              loading={estado === "cargando"}
              rowKey={(u) => u.id}
              actions={(u) => (
                <ButtonLink href={`/administradora/estructura/unidad?unidad=${u.id}`} size="sm" variant="ghost" icon={PencilSimple}>
                  Editar <span className="sr-only">{u.id}</span>
                </ButtonLink>
              )}
              empty={
                <EmptyState
                  title="Aún no hay torres ni unidades"
                  description="Impórtalas desde Excel con una fila por unidad, o agrégalas una por una."
                  action={
                    <>
                      {importar}
                      {agregar("Agregar a mano")}
                    </>
                  }
                />
              }
            />
            <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filtradas.length} onChange={setPag} label="Páginas de unidades" />
          </div>
        </>
      )}
    </>
  );
}
