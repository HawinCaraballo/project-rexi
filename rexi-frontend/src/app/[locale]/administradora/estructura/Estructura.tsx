"use client";

import { useEffect, useState } from "react";
import { Link, useRouter } from "@/i18n/navigation";
import { CheckCircle, FileXls, PencilSimple, Plus } from "@phosphor-icons/react";
import { conjunto, torres, unidades, type Unidad } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId, useStructure } from "@/modules/residential/hooks/useResidential";
import { unitLabel } from "@/modules/residential/types";
import { useComplexStore } from "@/store/complexStore";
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

/** Fila de la tabla: sale de los datos de ejemplo o de la API. */
type Fila = {
  key: string;
  etiqueta: string;
  editar: string;
  piso: number | null;
  area: number | null;
  /** null = «Sin coeficiente» (cuota fija). */
  coef: number | null;
  parqueaderos: string[];
  deposito: string | null;
};

/** Lo que la pantalla muestra, ya calculado. */
type Datos = {
  corto: string;
  torres: { id: string; nombre: string }[];
  filas: Fila[];
  /** Unidades después del filtro de torre (para la paginación). */
  total: number;
  /** Unidades del conjunto, sin filtro. */
  unidades: number;
  suma: number;
  fija: boolean;
  valor: number | null;
  sinValor: boolean;
  pendientes: number;
};

const columnas: Column<Fila>[] = [
  { key: "unidad", header: "Unidad", mobile: "title", render: (u) => u.etiqueta },
  { key: "piso", header: "Piso", numeric: true, mobile: "hidden", render: (u) => u.piso ?? "—" },
  { key: "area", header: "Área", numeric: true, render: (u) => (u.area === null ? "—" : `${u.area} m²`) },
  {
    key: "coef",
    header: "Coeficiente",
    numeric: true,
    render: (u) => (u.coef === null ? <span className="text-text-tertiary">Sin coeficiente</span> : formatPct(u.coef)),
  },
  { key: "parq", header: "Parqueaderos", render: (u) => (u.parqueaderos.length ? u.parqueaderos.join(", ") : "Ninguno") },
  { key: "dep", header: "Depósito", render: (u) => u.deposito ?? "Ninguno" },
];

type Props = { estado: string; nuevo: boolean; guardada?: string; conjunto?: string };

export function Estructura(props: Props) {
  return USE_DEMO_DATA ? <EstructuraDemo {...props} /> : <EstructuraApi {...props} />;
}

/** Datos de ejemplo del prototipo, con sus escenarios. */
function EstructuraDemo({ estado, nuevo, guardada }: Props) {
  const [torre, setTorre] = useState("todas");
  const [pag, setPag] = useState(1);

  /* Escenario «descuadre»: un coeficiente quedó mal en la última importación (Supuesto del wireframe). */
  const lista = estado === "vacio" ? [] : estado === "descuadre" ? unidades.map((u) => (u.id === "A-102" ? { ...u, coeficiente: u.coeficiente - 0.2 } : u)) : unidades;
  const suma = lista.reduce((s, u) => s + u.coeficiente + u.coeficienteParqueadero + u.coeficienteDeposito, 0);
  const filtradas = torre === "todas" ? lista : lista.filter((u) => u.torreId === torre);
  const fija = estado === "cuota-fija";
  const fila = (u: Unidad): Fila => ({
    key: u.id,
    etiqueta: u.id,
    editar: `/administradora/estructura/unidad?unidad=${u.id}`,
    piso: u.piso,
    area: u.areaM2,
    coef: fija && SIN_COEFICIENTE.has(u.id) ? null : u.coeficiente,
    parqueaderos: u.parqueaderos,
    deposito: u.deposito ?? null,
  });
  const sinValor = estado === "sin-presupuesto";
  const datos: Datos = {
    corto: conjunto.nombre.replace("Conjunto Residencial ", ""),
    torres: torres.map((t) => ({ id: t.id, nombre: t.nombre })),
    filas: pagina(filtradas, pag, POR_PAGINA).map(fila),
    total: filtradas.length,
    unidades: lista.length,
    suma,
    fija,
    // Supuesto: valor de ejemplo de la cuota fija.
    valor: sinValor ? null : fija ? 560_000 : conjunto.presupuestoAnual,
    sinValor,
    pendientes: estado === "pendientes" ? FILAS_PENDIENTES : 0,
  };
  return <VistaEstructura estado={estado} nuevo={nuevo} guardada={guardada} datos={datos} torre={torre} setTorre={setTorre} pag={pag} setPag={setPag} />;
}

/** A2 Estructura con datos reales (E01 › CU-1.01.06). Paginación y filtro de torre en el servidor. */
function EstructuraApi({ nuevo, guardada, conjunto: elegido }: Props) {
  const router = useRouter();
  const listo = useRequireSession();
  const setActive = useComplexStore((s) => s.setActiveComplex);
  useEffect(() => {
    if (elegido) setActive(elegido);
  }, [elegido, setActive]);
  const activo = useActiveComplexId();
  const [torre, setTorre] = useState("todas");
  const [pag, setPag] = useState(1);
  const q = useStructure(listo ? activo.id : null, torre === "todas" ? undefined : torre, pag);

  // Sin conjuntos todavía: a «Mis conjuntos», donde se crea el primero.
  useEffect(() => {
    if (listo && !activo.loading && !activo.id) router.replace("/administradora/conjuntos");
  }, [listo, activo.loading, activo.id, router]);

  const s = q.data;
  const fija = s?.complex.feeMethod === "fixed";
  const datos: Datos = {
    corto: (s?.complex.name ?? "").replace("Conjunto Residencial ", ""),
    torres: (s?.towers ?? []).map((t) => ({ id: t.id, nombre: t.name })),
    filas: (s?.units.items ?? []).map((u) => ({
      key: u.id,
      etiqueta: unitLabel(u),
      editar: `/administradora/estructura/unidad?unidad=${u.id}`,
      piso: u.floor,
      area: u.areaSqm,
      coef: u.coefficient,
      parqueaderos: u.parkingSlots,
      deposito: u.storage,
    })),
    total: s?.units.totalCount ?? 0,
    unidades: s?.unitCount ?? 0,
    suma: s?.coefficientSum ?? 0,
    fija,
    valor: (fija ? s?.complex.fixedMonthlyFee : s?.complex.annualBudget) ?? null,
    sinValor: s?.warnings.feeValueMissing ?? false,
    pendientes: s?.pendingImport?.rows ?? 0,
  };
  const estado = q.isError ? "error" : !s ? "cargando" : s.unitCount === 0 ? "vacio" : "normal";
  return (
    <VistaEstructura
      estado={estado}
      nuevo={nuevo}
      guardada={guardada}
      datos={datos}
      torre={torre}
      setTorre={setTorre}
      pag={pag}
      setPag={setPag}
      reintentar={() => void q.refetch()}
    />
  );
}

function VistaEstructura({
  estado,
  nuevo,
  guardada,
  datos,
  torre,
  setTorre,
  pag,
  setPag,
  reintentar,
}: {
  estado: string;
  nuevo: boolean;
  guardada?: string;
  datos: Datos;
  torre: string;
  setTorre: (v: string) => void;
  pag: number;
  setPag: (n: number) => void;
  reintentar?: () => void;
}) {
  const { corto, fija, suma, sinValor } = datos;
  const hay = datos.unidades > 0;
  const conDatos = hay && estado !== "error" && estado !== "tiempo-agotado";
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
        <Banner
          tone="error"
          action={
            reintentar ? (
              <Button size="sm" variant="secondary" onClick={reintentar}>
                Reintentar
              </Button>
            ) : (
              <ButtonLink href="/administradora/estructura" size="sm" variant="secondary">
                Reintentar
              </ButtonLink>
            )
          }
        >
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
            hay && (
              <Panel>
                <dl className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,9rem),1fr))] gap-6 tablet:grid-cols-4">
                  <Datum label="Torres" numeric>{datos.torres.length}</Datum>
                  <Datum label="Unidades" numeric>{datos.unidades}</Datum>
                  {/* Con cuota fija no se suman coeficientes: lo que cuenta es el valor de la cuota. */}
                  {fija ? <Datum label="Cuota">Fija</Datum> : <Datum label="Suma de coeficientes" numeric>{formatPct(suma)}</Datum>}
                  <div className="flex flex-col gap-1">
                    <dt className="type-caption text-text-tertiary">{fija ? "Cuota mensual" : "Presupuesto anual"}</dt>
                    {/* «Editar» conserva el área táctil de 44 px con margen negativo, sin hacer más alta la fila. */}
                    <dd className="flex flex-wrap items-center gap-x-2 type-body">
                      <span className={sinValor || datos.valor === null ? "font-medium text-danger" : "tabular-nums"}>{sinValor || datos.valor === null ? "Sin definir" : formatCOP(datos.valor)}</span>
                      <Link href="/administradora/conjuntos/datos" className="-my-2.5 inline-flex min-h-target items-center rounded-sm type-label text-primary underline underline-offset-4 hover:text-primary-strong">
                        {sinValor ? "Definir" : "Editar"} <span className="sr-only">{fija ? "cuota mensual" : "presupuesto anual"}</span>
                      </Link>
                    </dd>
                  </div>
                </dl>
              </Panel>
            )
          )}

          {sinValor && (
            <Banner tone="warning" action={<ButtonLink href="/administradora/conjuntos/datos" size="sm" variant="secondary">Definir presupuesto</ButtonLink>}>
              Falta el presupuesto anual. Sin él no se pueden generar cuotas por coeficiente.
            </Banner>
          )}

          {datos.pendientes > 0 && (
            <Banner tone="warning" action={<ButtonLink href="/administradora/estructura/importar" size="sm" variant="secondary">Corregir filas</ButtonLink>}>
              {datos.pendientes} filas de la última importación quedaron sin cargar.
            </Banner>
          )}

          {hay && !fija && !cuadra(suma) && (
            <Banner tone="warning" action={<ButtonLink href={USE_DEMO_DATA ? "/administradora/estructura/importar?archivo=reimportacion" : "/administradora/estructura/importar"} size="sm" variant="secondary">Importar corrección</ButtonLink>}>
              Los coeficientes suman {formatPct(suma)}. Puedes seguir trabajando, pero no generar cuotas hasta que sumen 100 %.
            </Banner>
          )}

          {hay && (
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
              options={[{ value: "todas", label: "Todas" }, ...datos.torres.map((t) => ({ value: t.id, label: t.nombre }))]}
            />
          )}

          <div className="flex flex-col gap-4">
            <DataTable
              caption={`Unidades de ${corto}`}
              columns={columnas}
              rows={datos.filas}
              loading={estado === "cargando"}
              rowKey={(u) => u.key}
              actions={(u) => (
                <ButtonLink href={u.editar} size="sm" variant="ghost" icon={PencilSimple}>
                  Editar <span className="sr-only">{u.etiqueta}</span>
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
            <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : datos.total} onChange={setPag} label="Páginas de unidades" />
          </div>
        </>
      )}
    </>
  );
}
