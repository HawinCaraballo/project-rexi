"use client";

import { BarraLista } from "@/components/ui/BarraLista";
import { Filtrar } from "@/components/ui/Filtrar";
import { useState } from "react";
import { Warning } from "@phosphor-icons/react";
import { ActionBar } from "@/components/ui/ActionBar";
import { ResultadoIncierto, TiempoAgotado } from "@/components/ui/Estados";
import { AHORA } from "@/data";
import { UndoToast } from "@/components/ui/UndoToast";
import { useSalida } from "@/components/ui/Movimiento";
import { residentes } from "@/data";
import { actualizarDemo, useDemo } from "@/lib/demo/store";
import { fechaCorta } from "@/lib/fechas";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox } from "@/components/ui/Choice";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { PageTitle } from "@/app/_wireframes/Shell";
import { textoAlerta, textoOrigen, textoTipo, vehiculosAdmin, type VehiculoAdmin } from "./datos";
import { iconoDeVehiculo } from "@/components/ui/iconos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { VehiculosApi } from "./VehiculosApi";

const HOY = AHORA.slice(0, 10);
/** Fecha de hace `n` días (AAAA-MM-DD), para los filtros de «Registrado». */
const hace = (n: number) => {
  const d = new Date(`${HOY}T12:00:00`);
  d.setDate(d.getDate() - n);
  return d.toISOString().slice(0, 10);
};
const desdeDe: Record<string, string> = { cualquiera: "", "7": hace(7), "30": hace(30) };

const POR_PAGINA = 20;

type Vista = "por-aprobar" | "alertas" | "aprobados" | "rechazados" | "baja";
type Torre = "todas" | "A" | "B";

const enVista: Record<Vista, (v: VehiculoAdmin) => boolean> = {
  "por-aprobar": (v) => v.estado === "por_aprobar",
  alertas: (v) => v.estado === "por_aprobar" && v.alertas.length > 0,
  aprobados: (v) => v.estado === "aprobado",
  rechazados: (v) => v.estado === "rechazado",
  baja: (v) => v.estado === "dado_de_baja",
};

export const vacios: Record<Vista, { title: string; description: string }> = {
  "por-aprobar": { title: "Nada por aprobar", description: "Cuando un residente registre un vehículo, aparece aquí." },
  alertas: { title: "Ningún vehículo con alertas", description: "Los que tengan una alerta se revisan uno por uno." },
  aprobados: { title: "Aún no hay vehículos aprobados", description: "Los que apruebes aparecen aquí." },
  rechazados: { title: "Ningún vehículo rechazado", description: "Los que rechaces aparecen aquí hasta que el residente los corrija." },
  baja: { title: "Ningún vehículo dado de baja", description: "Los que se den de baja aparecen aquí." },
};

const nombreDe = (id: string) => residentes.find((r) => r.id === id)?.nombre ?? "";

export function Vehiculos({ estado }: { estado: string }) {
  return USE_DEMO_DATA ? <VehiculosDemo estado={estado} /> : <VehiculosApi />;
}

/** Pantalla del prototipo con los datos de ejemplo y la barra de estados. */
function VehiculosDemo({ estado }: { estado: string }) {
  // Con datos, la lista es la del almacén de la demo: aprobar o rechazar le llega al residente.
  // Los demás escenarios de la barra de estados trabajan sobre una copia local de los de ejemplo.
  const usaAlmacen = estado === "normal";
  const { vehiculos } = useDemo();
  const [local, setLocal] = useState(estado === "vacio" ? vehiculosAdmin.filter((v) => v.estado !== "por_aprobar") : vehiculosAdmin);
  const lista = usaAlmacen ? vehiculos : local;
  const setLista = (cambio: (l: VehiculoAdmin[]) => VehiculoAdmin[]) =>
    usaAlmacen ? actualizarDemo((d) => ({ ...d, vehiculos: cambio(d.vehiculos) })) : setLocal(cambio);
  const [vista, setVista] = useState<Vista>("por-aprobar");
  const [torre, setTorre] = useState<Torre>("todas");
  const [elegidos, setElegidos] = useState<string[]>([]);
  const [pag, setPag] = useState(1);
  const [aprobando, setAprobando] = useState(false);
  const [deshacer, setDeshacer] = useState<{ ids: string[]; msg: string } | null>(null);
  const [registrado, setRegistrado] = useState("cualquiera");
  const desde = desdeDe[registrado];
  /** E1 en lote: cuántos se aprobaron y cuántos no. Los que fallaron siguen elegidos. */
  const [parcial, setParcial] = useState<{ ok: number; total: number } | null>(null);
  /** E2: el lote no respondió a tiempo. No se reintenta directo: primero se revisa la lista. */
  const [incierto, setIncierto] = useState(false);
  const { saliendo, sacar, cancelar } = useSalida();

  const filas = lista.filter((v) => enVista[vista](v) && (torre === "todas" || v.unidadId.startsWith(torre)) && (!desde || v.registrado >= desde)).toSorted((a, b) => a.registrado.localeCompare(b.registrado));
  const visibles = pagina(filas, pag, POR_PAGINA);
  // «Elegir todos» solo toma la página que se ve: nunca se aprueba algo que no está en pantalla.
  const loteables = vista === "por-aprobar" ? visibles.filter((v) => v.alertas.length === 0) : [];
  const todos = loteables.length > 0 && loteables.every((v) => elegidos.includes(v.id));

  const cambiar = <T,>(set: (x: T) => void) => (x: T) => {
    set(x);
    setPag(1);
    setElegidos([]);
  };

  function aprobar() {
    setAprobando(true);
    setParcial(null);
    setTimeout(() => {
      setAprobando(false);
      if (estado === "tiempo-agotado-lote") {
        setIncierto(true);
        setElegidos([]);
        return;
      }
      // Escenario de falla: en lote se guardan algunos y los que no siguen elegidos para reintentar.
      const fallan = estado === "error-accion" ? (elegidos.length === 1 ? 1 : elegidos.length >= 5 ? 2 : 1) : 0;
      const ok = elegidos.slice(0, elegidos.length - fallan);
      // K5: las filas aprobadas salen todas a la vez (sin escalonar) y luego cambian de estado.
      ok.forEach((id) => sacar(id, () => setLista((l) => l.map((v) => (v.id === id ? { ...v, estado: "aprobado" } : v)))));
      setElegidos(elegidos.slice(ok.length));
      if (fallan) return setParcial({ ok: ok.length, total: ok.length + fallan });
      setDeshacer({ ids: ok, msg: `${ok.length === 1 ? "Vehículo aprobado" : `${ok.length} vehículos aprobados`}. Le avisamos a cada residente.` });
      setPag(1);
    }, 800);
  }

  const elegir = (v: VehiculoAdmin, checked: boolean) => setElegidos((x) => (checked ? [...x, v.id] : x.filter((y) => y !== v.id)));
  const loteable = (v: VehiculoAdmin) => vista === "por-aprobar" && v.alertas.length === 0;

  const columnas: Column<VehiculoAdmin>[] = [
    // Columna propia para elegir: así la placa queda alineada en todas las filas, tenga casilla o no.
    ...(vista === "por-aprobar"
      ? [
          {
            key: "elegir",
            header: "",
            mobile: "hidden" as const,
            render: (v: VehiculoAdmin) =>
              loteable(v) ? (
                <label className="relative flex size-6 cursor-pointer items-center justify-center before:absolute before:-inset-2.5 before:content-['']">
                  <input
                    type="checkbox"
                    aria-label={`Elegir ${v.placa}`}
                    checked={elegidos.includes(v.id)}
                    onChange={(e) => elegir(v, e.target.checked)}
                    className="size-5 cursor-pointer accent-primary"
                  />
                </label>
              ) : null,
          },
        ]
      : []),
    {
      key: "placa",
      header: "Placa",
      mobile: "title",
      iconFor: (v) => iconoDeVehiculo(v.tipo),
      render: (v) => (
        <>
          {/* En la tarjeta de celular la casilla va con la placa; en la tabla tiene su columna. */}
          {loteable(v) && (
            <Checkbox label={v.placa} checked={elegidos.includes(v.id)} onChange={(e) => elegir(v, e.target.checked)} className="tablet:hidden [&_label]:type-label" />
          )}
          <span className={loteable(v) ? "hidden type-body-sm font-medium tablet:inline" : "type-body-sm font-medium"}>{v.placa}</span>
        </>
      ),
    },
    {
      key: "alertas",
      header: vista === "rechazados" ? "Motivo" : "Alertas",
      mobile: "status",
      alertFor: (v) =>
        v.estado === "rechazado"
          ? v.motivoRechazo ? { tone: "neutral", text: v.motivoRechazo } : undefined
          : v.alertas.length
            ? { tone: "warning", text: v.alertas.length === 1 ? textoAlerta[v.alertas[0]] : `${v.alertas.length} alertas` }
            : undefined,
      render: (v) =>
        v.estado === "rechazado" ? (
          <span className="text-text-secondary">{v.motivoRechazo}</span>
        ) : v.alertas.length ? (
          <span className="inline-flex items-start gap-1 font-medium text-text">
            <Warning size={16} aria-hidden className="mt-0.5 shrink-0 text-on-tertiary-tint" />
            {v.alertas.length === 1 ? textoAlerta[v.alertas[0]] : `${v.alertas.length} alertas`}
          </span>
        ) : (
          <span className="text-text-secondary">Sin alertas</span>
        ),
    },
    { key: "unidad", header: "Unidad", render: (v) => v.unidadId },
    { key: "vehiculo", header: "Vehículo", iconFor: (v) => iconoDeVehiculo(v.tipo), render: (v) => `${textoTipo[v.tipo]} ${v.marca}` },
    { key: "residente", header: "Residente", mobile: "hidden", render: (v) => nombreDe(v.residenteId) },
    { key: "fecha", header: "Registrado", render: (v) => fechaCorta(v.registrado) },
    { key: "origen", header: "Registrado por", mobile: "hidden", render: (v) => textoOrigen[v.origen] },
  ];

  return (
    <>
      <PageTitle title="Vehículos" description="Los registran los residentes y los apruebas tú. Mientras no lo apruebes, portería deja entrar al residente y te avisa." />
      {estado === "tiempo-agotado" ? (
        <TiempoAgotado reintentar="/administradora/vehiculos" />
      ) : estado === "error" ? (
        <Banner tone="error" action={<ButtonLink href="/administradora/vehiculos" size="sm" variant="secondary">Reintentar</ButtonLink>}>
          No se pudieron cargar los vehículos. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <div className="flex flex-col gap-4">
          {incierto && <ResultadoIncierto revisar="la vista «Aprobados»" href="/administradora/vehiculos" etiqueta="Recargar la lista" />}

          {/* «Elegir los de esta página» a la izquierda y «Filtrar» (estado, torre y fecha) a la derecha, en una línea. */}
          <BarraLista
            alinear="centro"
            filtro={
            <Filtrar
              grupos={[
                {
                  label: "Mostrar",
                  options: [
                    { value: "por-aprobar", label: "Por aprobar" },
                    { value: "alertas", label: "Con alertas" },
                    { value: "aprobados", label: "Aprobados" },
                    { value: "rechazados", label: "Rechazados" },
                    { value: "baja", label: "Dados de baja" },
                  ],
                  value: vista,
                  porDefecto: "por-aprobar",
                  onChange: (v) => cambiar(setVista)(v as Vista),
                },
                {
                  label: "Torre",
                  options: [
                    { value: "todas", label: "Todas" },
                    { value: "A", label: "Torre A" },
                    { value: "B", label: "Torre B" },
                  ],
                  value: torre,
                  porDefecto: "todas",
                  onChange: (v) => cambiar(setTorre)(v as typeof torre),
                },
                {
                  label: "Registrado",
                  options: [
                    { value: "cualquiera", label: "Cualquier fecha" },
                    { value: "7", label: "Últimos 7 días" },
                    { value: "30", label: "Últimos 30 días" },
                  ],
                  value: registrado,
                  porDefecto: "cualquiera",
                  onChange: (v) => cambiar(setRegistrado)(v),
                },
              ]}
            />
            }
          >
            {loteables.length > 0 && estado !== "cargando" && (
              <div className="flex flex-col">
                <Checkbox
                  label="Elegir los de esta página sin alertas"
                  checked={todos}
                  onChange={(e) => setElegidos(e.target.checked ? loteables.map((v) => v.id) : [])}
                />
                <p className="pl-8 type-body-sm text-text-secondary">Los que tienen alertas se revisan uno por uno.</p>
              </div>
            )}
          </BarraLista>
          <DataTable
            caption="Vehículos"
            columns={columnas}
            rows={visibles}
            loading={estado === "cargando"}
            rowKey={(v) => v.id}
            saliendo={saliendo}
            rowHref={(v) => `/administradora/vehiculos/detalle?id=${v.id}`}
            actions={(v) => (
              <ButtonLink href={`/administradora/vehiculos/detalle?id=${v.id}`} size="sm" variant="ghost">
                {v.estado === "por_aprobar" ? "Revisar" : "Ver"} <span className="sr-only">{v.placa}</span>
              </ButtonLink>
            )}
            empty={
              desde ? (
                <EmptyState
                  title="Ninguno registrado en ese rango"
                  description="Prueba con un rango más amplio."
                  action={<Button variant="secondary" onClick={() => cambiar(setRegistrado)("cualquiera")}>Ver cualquier fecha</Button>}
                />
              ) : (
                <EmptyState {...vacios[vista]} />
              )
            }
          />
          <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={cambiar(setPag)} label="Páginas de vehículos" />
          {parcial && elegidos.length > 0 && (
            <Banner tone="error">
              {parcial.ok
                ? `Se aprobaron ${parcial.ok} de ${parcial.total}. ${parcial.total - parcial.ok === 1 ? "1 no se guardó y sigue elegido" : `${parcial.total - parcial.ok} no se guardaron y siguen elegidos`}.`
                : `No se pudo aprobar. ${parcial.total === 1 ? "Sigue elegido" : "Siguen elegidos"}, intenta de nuevo.`}
            </Banner>
          )}
          {elegidos.length > 0 && (
            <ActionBar note={elegidos.length === 1 ? "1 elegido" : `${elegidos.length} elegidos`}>
              <Button loading={aprobando} onClick={aprobar}>
                {parcial ? "Reintentar" : `Aprobar ${elegidos.length === 1 ? "1 vehículo" : `${elegidos.length} vehículos`}`}
              </Button>
              <Button variant="ghost" onClick={() => {
                setElegidos([]);
                setParcial(null);
              }}>
                Quitar la selección
              </Button>
            </ActionBar>
          )}
        </div>
      )}
      <UndoToast
        open={deshacer !== null}
        message={deshacer?.msg ?? ""}
        onClose={() => setDeshacer(null)}
        onUndo={() => {
          cancelar();
          if (deshacer) setLista((l) => l.map((v) => (deshacer.ids.includes(v.id) ? { ...v, estado: "por_aprobar" } : v)));
          setDeshacer(null);
        }}
      />
    </>
  );
}
