"use client";

import { useState } from "react";
import { Warning } from "@phosphor-icons/react";
import { BarraLista } from "@/components/ui/BarraLista";
import { Filtrar } from "@/components/ui/Filtrar";
import { ActionBar } from "@/components/ui/ActionBar";
import { ResultadoIncierto } from "@/components/ui/Estados";
import { UndoToast } from "@/components/ui/UndoToast";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox } from "@/components/ui/Choice";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination } from "@/components/ui/Pagination";
import { iconoDeVehiculo } from "@/components/ui/iconos";
import { PageTitle } from "@/app/_wireframes/Shell";
import { fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId, useStructure } from "@/modules/residential/hooks/useResidential";
import { unitLabel } from "@/modules/residential/types";
import { useApproveBatch, useComplexVehicles, useUndoBatch } from "@/modules/security/hooks/useVehicles";
import type { AdminVehicle, VehicleView } from "@/modules/security/types";
import type { ApiError } from "@/types/api";
import { aTipo } from "@/app/[locale]/residente/vehiculos/MisVehiculosApi";
import { deAlertaApi, textoAlerta, textoTipo } from "./datos";
import { vacios } from "./Vehiculos";

const POR_PAGINA = 20;

/** Vista del prototipo ↔ vista del backend. */
const vistaApi = { "por-aprobar": "pending", alertas: "alerts", aprobados: "approved", rechazados: "rejected", baja: "deactivated" } as const satisfies Record<string, VehicleView>;
type Vista = keyof typeof vistaApi;

/** Fecha (AAAA-MM-DD, Colombia) de hace `n` días, para «Registrado». */
function hace(n: number) {
  const d = new Date(Date.now() - n * 86_400_000);
  return d.toLocaleDateString("en-CA", { timeZone: "America/Bogota" });
}

const textoDeAlertas = (v: AdminVehicle) => (v.alerts.length === 1 ? textoAlerta[deAlertaApi[v.alerts[0]]] : `${v.alerts.length} alertas`);
const origen = { resident: "Residente", import: "Importación" } as const;

/** A4 Vehículos contra la API (CU-1.03.06 y .08). */
export function VehiculosApi() {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const activo = listo ? complexId : null;
  const estructura = useStructure(activo, undefined, 1, 1);
  const torres = estructura.data?.towers ?? [];

  const [vista, setVista] = useState<Vista>("por-aprobar");
  const [torre, setTorre] = useState("todas");
  const [registrado, setRegistrado] = useState("cualquiera");
  const [pag, setPag] = useState(1);
  const [elegidos, setElegidos] = useState<string[]>([]);
  const [deshacer, setDeshacer] = useState<{ ids: string[]; msg: string } | null>(null);
  /** E1 en lote: cuántos se aprobaron y cuántos no. Los que fallaron siguen elegidos. */
  const [parcial, setParcial] = useState<{ ok: number; total: number } | null>(null);
  /** E2: el lote no respondió a tiempo. No se reintenta directo: primero se revisa la lista. */
  const [incierto, setIncierto] = useState(false);

  const since = registrado === "cualquiera" ? undefined : hace(Number(registrado));
  const q = useComplexVehicles(activo, { view: vistaApi[vista], towerId: torre === "todas" ? undefined : torre, since, page: pag, pageSize: POR_PAGINA });
  const aprobarLote = useApproveBatch(activo);
  const deshacerLote = useUndoBatch(activo);

  const filas = q.data?.items ?? [];
  // «Elegir todos» solo toma la página que se ve: nunca se aprueba algo que no está en pantalla.
  const loteables = vista === "por-aprobar" ? filas.filter((v) => v.alerts.length === 0) : [];
  const todos = loteables.length > 0 && loteables.every((v) => elegidos.includes(v.id));
  const loteable = (v: AdminVehicle) => vista === "por-aprobar" && v.alerts.length === 0;
  const elegir = (v: AdminVehicle, checked: boolean) => setElegidos((x) => (checked ? [...x, v.id] : x.filter((y) => y !== v.id)));

  const cambiar = <T,>(set: (x: T) => void) => (x: T) => {
    set(x);
    setPag(1);
    setElegidos([]);
    setParcial(null);
  };

  async function aprobar() {
    setParcial(null);
    setIncierto(false);
    try {
      const r = await aprobarLote.mutateAsync(elegidos);
      const fallidos = elegidos.filter((id) => !r.approved.includes(id));
      setElegidos(fallidos);
      if (fallidos.length) return setParcial({ ok: r.approved.length, total: r.approved.length + fallidos.length });
      const n = r.approved.length;
      setDeshacer({ ids: r.approved, msg: `${n === 1 ? "Vehículo aprobado" : `${n} vehículos aprobados`}. Le avisamos a cada residente.` });
      setPag(1);
    } catch (e) {
      if ((e as ApiError).status === 0) {
        setIncierto(true);
        setElegidos([]);
      } else setParcial({ ok: 0, total: elegidos.length });
    }
  }

  const columnas: Column<AdminVehicle>[] = [
    ...(vista === "por-aprobar"
      ? [
          {
            key: "elegir",
            header: "",
            mobile: "hidden" as const,
            render: (v: AdminVehicle) =>
              loteable(v) ? (
                <label className="relative flex size-6 cursor-pointer items-center justify-center before:absolute before:-inset-2.5 before:content-['']">
                  <input type="checkbox" aria-label={`Elegir ${v.plate}`} checked={elegidos.includes(v.id)} onChange={(e) => elegir(v, e.target.checked)} className="size-5 cursor-pointer accent-primary" />
                </label>
              ) : null,
          },
        ]
      : []),
    {
      key: "placa",
      header: "Placa",
      mobile: "title",
      iconFor: (v) => iconoDeVehiculo(aTipo[v.type]),
      render: (v) => (
        <>
          {loteable(v) && <Checkbox label={v.plate} checked={elegidos.includes(v.id)} onChange={(e) => elegir(v, e.target.checked)} className="tablet:hidden [&_label]:type-label" />}
          <span className={loteable(v) ? "hidden type-body-sm font-medium tablet:inline" : "type-body-sm font-medium"}>{v.plate}</span>
        </>
      ),
    },
    {
      key: "alertas",
      header: vista === "rechazados" ? "Motivo" : "Alertas",
      mobile: "status",
      alertFor: (v) =>
        v.status === "rejected"
          ? v.rejectionReason ? { tone: "neutral", text: v.rejectionReason } : undefined
          : v.alerts.length ? { tone: "warning", text: textoDeAlertas(v) } : undefined,
      render: (v) =>
        v.status === "rejected" ? (
          <span className="text-text-secondary">{v.rejectionReason}</span>
        ) : v.alerts.length ? (
          <span className="inline-flex items-start gap-1 font-medium text-text">
            <Warning size={16} aria-hidden className="mt-0.5 shrink-0 text-on-tertiary-tint" />
            {textoDeAlertas(v)}
          </span>
        ) : (
          <span className="text-text-secondary">Sin alertas</span>
        ),
    },
    { key: "unidad", header: "Unidad", render: (v) => unitLabel(v) },
    { key: "vehiculo", header: "Vehículo", iconFor: (v) => iconoDeVehiculo(aTipo[v.type]), render: (v) => `${textoTipo[aTipo[v.type]]} ${v.brand}` },
    { key: "residente", header: "Residente", mobile: "hidden", render: (v) => v.residentName ?? "" },
    { key: "fecha", header: "Registrado", render: (v) => fechaCorta(v.registeredAt.slice(0, 10)) },
    { key: "origen", header: "Registrado por", mobile: "hidden", render: (v) => origen[v.origin] },
  ];

  return (
    <>
      <PageTitle title="Vehículos" description="Los registran los residentes y los apruebas tú. Mientras no lo apruebes, portería deja entrar al residente y te avisa." />
      {q.isError && !q.data ? (
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
          No se pudieron cargar los vehículos. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <div className="flex flex-col gap-4">
          {incierto && <ResultadoIncierto revisar="la vista «Aprobados»" href="/administradora/vehiculos" etiqueta="Recargar la lista" />}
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
                    options: [{ value: "todas", label: "Todas" }, ...torres.map((t) => ({ value: t.id, label: `Torre ${t.name}` }))],
                    value: torre,
                    porDefecto: "todas",
                    onChange: (v) => cambiar(setTorre)(v),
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
            {loteables.length > 0 && (
              <div className="flex flex-col">
                <Checkbox label="Elegir los de esta página sin alertas" checked={todos} onChange={(e) => setElegidos(e.target.checked ? loteables.map((v) => v.id) : [])} />
                <p className="pl-8 type-body-sm text-text-secondary">Los que tienen alertas se revisan uno por uno.</p>
              </div>
            )}
          </BarraLista>
          <DataTable
            caption="Vehículos"
            columns={columnas}
            rows={filas}
            loading={q.isPending}
            rowKey={(v) => v.id}
            rowHref={(v) => `/administradora/vehiculos/detalle?id=${v.id}`}
            actions={(v) => (
              <ButtonLink href={`/administradora/vehiculos/detalle?id=${v.id}`} size="sm" variant="ghost">
                {v.status === "pendingApproval" ? "Revisar" : "Ver"} <span className="sr-only">{v.plate}</span>
              </ButtonLink>
            )}
            empty={
              since ? (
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
          <Pagination page={pag} pageSize={POR_PAGINA} total={q.data?.totalCount ?? 0} onChange={cambiar(setPag)} label="Páginas de vehículos" />
          {parcial && elegidos.length > 0 && (
            <Banner tone="error">
              {parcial.ok
                ? `Se aprobaron ${parcial.ok} de ${parcial.total}. ${parcial.total - parcial.ok === 1 ? "1 no se guardó y sigue elegido" : `${parcial.total - parcial.ok} no se guardaron y siguen elegidos`}.`
                : `No se pudo aprobar. ${parcial.total === 1 ? "Sigue elegido" : "Siguen elegidos"}, intenta de nuevo.`}
            </Banner>
          )}
          {elegidos.length > 0 && (
            <ActionBar note={elegidos.length === 1 ? "1 elegido" : `${elegidos.length} elegidos`}>
              <Button loading={aprobarLote.isPending} onClick={() => void aprobar()}>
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
          if (deshacer) deshacerLote.mutate(deshacer.ids);
          setDeshacer(null);
        }}
      />
    </>
  );
}
