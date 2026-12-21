"use client";

import { useEffect, useRef, useState, type ReactNode } from "react";
import { CheckCircle, DownloadSimple, Plus } from "@phosphor-icons/react";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/DataTable";
import { ErrorAccion, Progreso } from "@/components/ui/Estados";
import { Select, TextArea } from "@/components/ui/Field";
import { guardarArchivo } from "@/lib/archivos";
import { formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useAssemblyReport } from "@/modules/reports/hooks/useReports";
import { reportService } from "@/modules/reports/services/reportService";
import type { SeccionInforme } from "@/modules/reports/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { Desglose, Indicadores } from "./Informe";

const plural = (n: number, uno: string, varios: string) =>
  `${n} ${n === 1 ? uno : varios}`;
const pct = (a: number, b: number) =>
  b ? `${Math.round((a / b) * 100)} %` : "Sin datos";
/** Secciones del PDF: el avance se cuenta por sección. */
const SECCIONES = 6;
/** Supuesto del prototipo: el aviso «Sigue generándose» sale a los 10 s. */
const LENTO_MS = 10_000;

/** Mes de hoy en Bogotá, AAAA-MM. */
function mesDeHoy() {
  const p = new Intl.DateTimeFormat("en-CA", {
    year: "numeric",
    month: "2-digit",
    timeZone: "America/Bogota",
  }).formatToParts(new Date());
  return `${p.find((x) => x.type === "year")!.value}-${p.find((x) => x.type === "month")!.value}`;
}

/** Sección con una nota opcional para la asamblea. Sin datos: lo dice, sin ceros engañosos. */
function Seccion(props: {
  id: SeccionInforme;
  titulo: string;
  sinDatos: boolean;
  nota: string | undefined;
  onNota: (v: string) => void;
  children: ReactNode;
}) {
  const { id, titulo, sinDatos, nota, onNota, children } = props;
  return (
    <Panel title={titulo}>
      {sinDatos ? (
        <p className="type-body text-text-secondary">
          Sin datos en este periodo.
        </p>
      ) : (
        children
      )}
      {nota !== undefined ? (
        <TextArea
          id={`nota-${id}`}
          label="Nota para la asamblea"
          rows={2}
          maxLength={600}
          autoFocus
          className="max-w-reading"
          value={nota}
          onChange={(e) => onNota(e.target.value)}
        />
      ) : (
        <div>
          <Button
            variant="ghost"
            size="sm"
            icon={Plus}
            className="-ml-3"
            onClick={() => onNota("")}
            aria-label={`Agregar nota a ${titulo}`}
          >
            Agregar nota
          </Button>
        </div>
      )}
    </Panel>
  );
}

export function InformeApi() {
  useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const hoy = mesDeHoy();
  const anio = hoy.slice(0, 4);
  const meses = Array.from(
    { length: 12 },
    (_, i) => `${anio}-${String(i + 1).padStart(2, "0")}`,
  );

  const [modo, setModo] = useState<"anio" | "rango">("anio");
  const [desde, setDesde] = useState(`${anio}-01`);
  const [hasta, setHasta] = useState(hoy);
  const [notas, setNotas] = useState<Partial<Record<SeccionInforme, string>>>(
    {},
  );
  const [listo, setListo] = useState(false);
  const [fallo, setFallo] = useState(false);
  const [enCurso, setEnCurso] = useState(false);
  const [hechas, setHechas] = useState(0);
  const [lento, setLento] = useState(false);
  const relojes = useRef<ReturnType<typeof setTimeout>[]>([]);
  const corte = useRef<AbortController | null>(null);
  const parar = () => {
    relojes.current.forEach(clearTimeout);
    relojes.current = [];
  };
  useEffect(
    () => () => {
      parar();
      corte.current?.abort();
    },
    [],
  );

  const p =
    modo === "anio"
      ? { desde: `${anio}-01`, hasta: `${anio}-12` }
      : { desde, hasta };
  const archivo = modo === "anio" ? anio : `${desde}-a-${hasta}`;
  const rangoMalo = modo === "rango" && hasta < desde;
  const q = useAssemblyReport(complexId, p.desde, p.hasta, !rangoMalo);
  const r = q.data;
  const nota = (id: SeccionInforme) => ({
    nota: notas[id],
    onNota: (v: string) => setNotas((n) => ({ ...n, [id]: v })),
  });

  const descargar = async () => {
    if (!complexId) return;
    parar();
    const control = new AbortController();
    corte.current = control;
    setEnCurso(true);
    setFallo(false);
    setListo(false);
    setLento(false);
    setHechas(0);
    // El avance se queda en la penúltima sección hasta que llega el archivo.
    for (let i = 1; i < SECCIONES; i++)
      relojes.current.push(setTimeout(() => setHechas(i), i * 240));
    relojes.current.push(setTimeout(() => setLento(true), LENTO_MS));
    try {
      const blob = await reportService.assemblyPdf(
        complexId,
        p.desde,
        p.hasta,
        notas,
        control.signal,
      );
      setHechas(SECCIONES);
      guardarArchivo(blob, `informe-asamblea-${archivo}.pdf`);
      setListo(true);
    } catch {
      if (!control.signal.aborted) setFallo(true);
    } finally {
      parar();
      setEnCurso(false);
      setLento(false);
    }
  };

  if (q.isError && !r)
    return (
      <Banner
        tone="error"
        action={
          <Button
            size="sm"
            variant="secondary"
            onClick={() => void q.refetch()}
          >
            Reintentar
          </Button>
        }
      >
        No se pudo armar el informe. Revisa la conexión e intenta de nuevo.
      </Banner>
    );

  const nuevo = !!r && !rangoMalo && (!r.dataSince || p.hasta < r.dataSince);
  const parcial =
    !!r &&
    !rangoMalo &&
    !nuevo &&
    !!r.dataSince &&
    (p.desde < r.dataSince || p.hasta > hoy);
  const c = r?.portfolio;
  // Los tres grupos suman 100 %: al día se calcula como el resto, para que el redondeo no dé 101 %.
  const pUna = c && c.units ? Math.round((c.oneOverdue / c.units) * 100) : 0;
  const pDos = c && c.units ? Math.round((c.twoOrMore / c.units) * 100) : 0;

  return (
    <>
      <div className="flex flex-col gap-4 tablet:flex-row">
        <Select
          label="Periodo"
          className="w-full tablet:max-w-filter"
          value={modo}
          onChange={(e) => {
            setModo(e.target.value as "anio" | "rango");
            setListo(false);
          }}
        >
          <option value="anio">Año {anio}</option>
          <option value="rango">Rango de meses</option>
        </Select>
        {modo === "rango" && (
          <>
            <Select
              label="Desde"
              className="w-full tablet:max-w-filter"
              value={desde}
              onChange={(e) => {
                setDesde(e.target.value);
                setListo(false);
              }}
            >
              {meses.map((m) => (
                <option key={m} value={m}>
                  {nombrePeriodo(m)}
                </option>
              ))}
            </Select>
            <Select
              label="Hasta"
              className="w-full tablet:max-w-filter"
              value={hasta}
              error={
                rangoMalo ? "Debe ser igual o después de «Desde»" : undefined
              }
              onChange={(e) => {
                setHasta(e.target.value);
                setListo(false);
              }}
            >
              {meses.map((m) => (
                <option key={m} value={m}>
                  {nombrePeriodo(m)}
                </option>
              ))}
            </Select>
          </>
        )}
      </div>
      {parcial && r?.dataSince && (
        <Banner tone="info">
          Hay datos desde {nombrePeriodo(r.dataSince).toLowerCase()}. Los meses
          sin datos no salen en el informe.
        </Banner>
      )}
      {nuevo && (
        <Banner tone="info">
          El conjunto empezó a usar la plataforma hace poco. Cada sección
          muestra lo que hay.
        </Banner>
      )}
      {listo && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle
            size={24}
            aria-hidden
            className="shrink-0 text-secondary"
          />
          El PDF quedó en tus descargas como informe-asamblea-{archivo}.pdf.
        </p>
      )}

      {!r ? (
        <div aria-busy="true" className="flex flex-col gap-4">
          <span className="sr-only">Armando el informe</span>
          {[0, 1, 2].map((i) => (
            <Skeleton key={i} className="h-32 w-full" />
          ))}
        </div>
      ) : (
        <>
          <Seccion
            id="recaudo"
            titulo="Recaudo"
            sinDatos={!r.collection}
            {...nota("recaudo")}
          >
            {r.collection && (
              <Indicadores
                items={[
                  { label: "Facturado", valor: formatCOP(r.collection.billed) },
                  {
                    label: "Recaudado",
                    valor: formatCOP(r.collection.collected),
                  },
                  {
                    label: "Recaudo",
                    valor: pct(r.collection.collected, r.collection.billed),
                    destacado: true,
                  },
                ]}
              />
            )}
          </Seccion>

          <Seccion
            id="cartera"
            titulo={`Cartera y mora al ${fechaCorta(r.cutOff)}`}
            sinDatos={!c || c.units === 0}
            {...nota("cartera")}
          >
            {c && (
              <>
                <Indicadores
                  items={[
                    {
                      label: "Unidades al día",
                      valor: `${100 - pUna - pDos} %`,
                    },
                    {
                      label: "Saldo en mora",
                      valor: formatCOP(c.arrearsBalance),
                    },
                    {
                      label: "1 cuota vencida",
                      valor: plural(c.oneOverdue, "unidad", "unidades"),
                      nota: `${pUna} % del conjunto`,
                    },
                    {
                      label: "2 o más cuotas vencidas",
                      valor: plural(c.twoOrMore, "unidad", "unidades"),
                      nota: `${pDos} % del conjunto`,
                    },
                  ]}
                />
                <p className="type-body-sm text-text-secondary">
                  Sin nombres ni montos por unidad. La cartera por unidad no
                  sale de aquí.
                </p>
              </>
            )}
          </Seccion>

          <Seccion id="pqrs" titulo="PQRS" sinDatos={!r.pqrs} {...nota("pqrs")}>
            {r.pqrs && (
              <>
                <Indicadores
                  items={[
                    { label: "Radicadas", valor: r.pqrs.filed },
                    {
                      label: "Respuesta promedio",
                      valor:
                        r.pqrs.averageBusinessDays === null
                          ? "Sin respuestas"
                          : plural(
                              r.pqrs.averageBusinessDays,
                              "día hábil",
                              "días hábiles",
                            ),
                    },
                    { label: "Sin respuesta", valor: r.pqrs.unanswered },
                    { label: "Vencidas", valor: r.pqrs.overdue },
                  ]}
                />
                <Desglose
                  titulo="Por tipo"
                  items={r.pqrs.byCategory.map((x) => ({
                    label: x.label,
                    n: x.count,
                  }))}
                />
              </>
            )}
          </Seccion>

          <Seccion
            id="zonas"
            titulo="Zonas comunes"
            sinDatos={!r.zones}
            {...nota("zonas")}
          >
            {r.zones && (
              <Desglose
                titulo="Reservas por zona"
                items={r.zones.map((x) => ({
                  label: x.label,
                  n: x.count,
                  texto: x.count === 1 ? "1 reserva" : `${x.count} reservas`,
                }))}
              />
            )}
          </Seccion>

          <Seccion
            id="accesos"
            titulo="Accesos"
            sinDatos={!r.access}
            {...nota("accesos")}
          >
            {r.access && (
              <Indicadores
                items={[
                  {
                    label: "Visitantes",
                    valor: r.access.visitors.toLocaleString("es-CO"),
                  },
                  {
                    label: "Entradas de vehículos",
                    valor: r.access.vehicleEntries.toLocaleString("es-CO"),
                  },
                  {
                    label: "Encomiendas",
                    valor: r.access.parcels.toLocaleString("es-CO"),
                  },
                ]}
              />
            )}
          </Seccion>

          <Seccion
            id="gastos"
            titulo="Gastos y presupuesto"
            sinDatos={!r.expenses}
            {...nota("gastos")}
          >
            {r.expenses && (
              <>
                <Indicadores
                  items={[
                    {
                      label: "Total de gastos",
                      valor: formatCOP(r.expenses.total),
                    },
                    ...(r.expenses.budgeted !== null &&
                    r.expenses.executionPercent !== null
                      ? [
                          {
                            label: "Ejecución del presupuesto",
                            valor: `${r.expenses.executionPercent} %`,
                            nota: `de ${formatCOP(r.expenses.budgeted)}`,
                          },
                        ]
                      : []),
                  ]}
                />
                <Desglose
                  titulo="Por categoría"
                  items={r.expenses.byCategory.map((x) => ({
                    label: x.label,
                    n: x.amount,
                    texto: formatCOP(x.amount),
                  }))}
                />
              </>
            )}
          </Seccion>
        </>
      )}

      {enCurso && (
        <div className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card">
          <Progreso
            texto="Secciones del PDF"
            actual={hechas}
            total={SECCIONES}
          />
          {lento && (
            <div className="flex flex-col gap-4 tablet:flex-row tablet:items-center tablet:justify-between">
              <p className="type-body-sm text-text-secondary">
                Sigue generándose.
              </p>
              <Button variant="ghost" onClick={() => corte.current?.abort()}>
                Cancelar
              </Button>
            </div>
          )}
        </div>
      )}
      {/* El error va sobre la barra de acciones y las notas se conservan. */}
      {fallo && <ErrorAccion que="generar el PDF" />}
      <ActionBar note="Las notas salen en el PDF debajo de su sección. Es un resumen de gestión y no reemplaza los estados financieros del contador.">
        <Button
          icon={DownloadSimple}
          loading={enCurso}
          disabled={!r || rangoMalo}
          onClick={() => void descargar()}
        >
          {fallo ? "Reintentar" : "Descargar PDF"}
        </Button>
      </ActionBar>
    </>
  );
}
