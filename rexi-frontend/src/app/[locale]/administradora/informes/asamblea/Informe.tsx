"use client";

import { useEffect, useRef, useState, type ReactNode } from "react";
import { CheckCircle, DownloadSimple, Plus } from "@phosphor-icons/react";
import { Brillo, conBrillo } from "@/components/ui/Brillo";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Skeleton } from "@/components/ui/DataTable";
import { ErrorAccion, Progreso, TiempoAgotado } from "@/components/ui/Estados";
import { Select, TextArea } from "@/components/ui/Field";
import { cx, formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { AHORA } from "@/data";
import { Panel } from "@/app/_wireframes/Shell";
import { ANIO, DATOS_DESDE, HASTA_HOY, accesos, antiguedad, meses, recaudo, resumenPqrs, usoZonas } from "./datos";

/** Porcentaje entero para la asamblea: 83 %. */
const plural = (n: number, uno: string, varios: string) => `${n} ${n === 1 ? uno : varios}`;
const PATH = "/administradora/informes/asamblea";
/** Secciones del PDF: el avance se cuenta por sección. */
const SECCIONES = 5;
/** Supuesto: el aviso «Sigue generándose» sale a los 10 s. En el escenario «PDF lento» se ve de una vez. */
const LENTO_MS = 10_000;
const pct = (a: number, b: number) => (b ? `${Math.round((a / b) * 100)} %` : "Sin datos");

/**
 * Indicadores principales: cada cifra en su propia caja, la etiqueta arriba y el número grande.
 * `nota` es una línea de apoyo bajo el número (por ejemplo, el porcentaje).
 */
export function Indicadores({ items }: { items: { label: string; valor: ReactNode; nota?: string; destacado?: boolean }[] }) {
  return (
    <dl className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,12rem),1fr))] gap-3">
      {items.map((x) => {
        // La tarjeta destacada de la pantalla: azul noche con Brillo (una sola por pantalla).
        if (x.destacado)
          return (
            <div key={x.label} data-surface="dark" className={cx("flex flex-col gap-1 rounded-md bg-primary p-4 text-on-primary", conBrillo)}>
              <Brillo />
              <dt className="type-body-sm text-on-primary">{x.label}</dt>
              <dd className="type-title-2 tabular-nums">{x.valor}</dd>
              {x.nota && <dd className="type-body-sm text-on-primary">{x.nota}</dd>}
            </div>
          );
        return (
          <div key={x.label} className="flex flex-col gap-1 rounded-md bg-surface-subtle p-4">
            <dt className="type-body-sm text-text-secondary">{x.label}</dt>
            <dd className="type-title-2 tabular-nums text-text">{x.valor}</dd>
            {x.nota && <dd className="type-body-sm text-text-secondary">{x.nota}</dd>}
          </div>
        );
      })}
    </dl>
  );
}

/**
 * Desglose de un total (por categoría, por zona): una fila por parte, con su número y una barra proporcional.
 * La barra es apoyo visual (oculta al lector): el número va en texto.
 */
export function Desglose({ titulo, items }: { titulo: string; items: { label: string; n: number; texto?: string }[] }) {
  const max = Math.max(1, ...items.map((x) => x.n));
  return (
    <div className="flex flex-col gap-2">
      <h3 className="type-label">{titulo}</h3>
      <ul className="flex flex-col gap-2">
        {items.map((x) => (
          <li key={x.label} className="grid grid-cols-[minmax(6rem,10rem)_1fr_auto] items-center gap-3 type-body-sm">
            <span className="text-text">{x.label}</span>
            <span aria-hidden className="h-2 overflow-hidden rounded-full bg-surface-subtle">
              <span className="block h-full rounded-full bg-primary" style={{ width: `${(x.n / max) * 100}%` }} />
            </span>
            <span className="text-right font-semibold tabular-nums text-text">{x.texto ?? x.n}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}

/**
 * Sección del informe: cifras y una nota opcional para la asamblea. Sin datos: lo dice, sin ceros engañosos.
 * La nota no ocupa espacio hasta que se pide con «Agregar nota».
 */
function Seccion({ id, titulo, sinDatos, children }: { id: string; titulo: string; sinDatos: boolean; children: ReactNode }) {
  const [conNota, setConNota] = useState(false);
  return (
    <Panel title={titulo}>
      {sinDatos ? <p className="type-body text-text-secondary">Sin datos en este periodo.</p> : children}
      {conNota ? (
        <TextArea id={`nota-${id}`} label="Nota para la asamblea" rows={2} maxLength={600} autoFocus className="max-w-reading" />
      ) : (
        <div>
          <Button variant="ghost" size="sm" icon={Plus} className="-ml-3" onClick={() => setConNota(true)} aria-label={`Agregar nota a ${titulo}`}>
            Agregar nota
          </Button>
        </div>
      )}
    </Panel>
  );
}

export function Informe({ estado }: { estado: string }) {
  const [modo, setModo] = useState<"anio" | "rango">("rango");
  const [desde, setDesde] = useState("2026-10");
  const [hasta, setHasta] = useState("2026-12");
  const [generando, setGenerando] = useState(false);
  const [listo, setListo] = useState(false);
  const [fallo, setFallo] = useState(false);
  // E3: avance del PDF por sección. «PDF lento» arranca detenido en la sección 3 con el aviso.
  const lentoFijo = estado === "pdf-lento";
  const [hechas, setHechas] = useState(lentoFijo ? 3 : 0);
  const [lento, setLento] = useState(lentoFijo);
  const [enCurso, setEnCurso] = useState(lentoFijo);
  const relojes = useRef<ReturnType<typeof setTimeout>[]>([]);
  const parar = () => {
    relojes.current.forEach(clearTimeout);
    relojes.current = [];
  };
  useEffect(() => parar, []);
  const p = modo === "anio" ? { desde: `${ANIO}-01`, hasta: `${ANIO}-12` } : { desde, hasta };
  const archivo = modo === "anio" ? ANIO : `${desde}-a-${hasta}`;
  const rangoMalo = modo === "rango" && hasta < desde;
  const nuevo = estado === "sin-datos";

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={PATH} />;

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/informes/asamblea" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos armar el informe.
      </Banner>
    );

  const r = recaudo(p.desde, p.hasta);
  const a = antiguedad();
  const ac = accesos(p.desde, p.hasta);
  // Los tres grupos suman 100 %: al día se calcula como el resto, para que el redondeo no dé 101 %.
  const pUna = Math.round((a.una / a.total) * 100);
  const pDos = Math.round((a.dosOMas / a.total) * 100);
  const q = resumenPqrs(p.desde, p.hasta);
  const z = usoZonas(p.desde, p.hasta);

  return (
    <>
      <div className="flex flex-col gap-4 tablet:flex-row">
        <Select label="Periodo" className="w-full tablet:max-w-filter" value={modo} onChange={(e) => {
          setModo(e.target.value as "anio" | "rango");
          setListo(false);
        }}>
          <option value="anio">Año {ANIO}</option>
          <option value="rango">Rango de meses</option>
        </Select>
        {modo === "rango" && (
          <>
            <Select label="Desde" className="w-full tablet:max-w-filter" value={desde} onChange={(e) => {
              setDesde(e.target.value);
              setListo(false);
            }}>
              {meses.map((m) => (
                <option key={m} value={m}>
                  {nombrePeriodo(m)}
                </option>
              ))}
            </Select>
            <Select label="Hasta" className="w-full tablet:max-w-filter" value={hasta} error={rangoMalo ? "Debe ser igual o después de «Desde»" : undefined} onChange={(e) => {
              setHasta(e.target.value);
              setListo(false);
            }}>
              {meses.map((m) => (
                <option key={m} value={m}>
                  {nombrePeriodo(m)}
                </option>
              ))}
            </Select>
          </>
        )}
      </div>
      {!nuevo && !rangoMalo && (p.desde < DATOS_DESDE || p.hasta > HASTA_HOY) && <Banner tone="info">Hay datos desde {nombrePeriodo(DATOS_DESDE).toLowerCase()}. Los meses sin datos no salen en el informe.</Banner>}
      {nuevo && <Banner tone="info">El conjunto empezó a usar la plataforma hace poco. Cada sección muestra lo que hay.</Banner>}
      {listo && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          El PDF quedó en tus descargas como informe-asamblea-{archivo}.pdf.
        </p>
      )}

      {estado === "cargando" ? (
        <div aria-busy="true" className="flex flex-col gap-4">
          <span className="sr-only">Armando el informe</span>
          {[0, 1, 2].map((i) => (
            <Skeleton key={i} className="h-32 w-full" />
          ))}
        </div>
      ) : (
        <>
          <Seccion id="recaudo" titulo="Recaudo" sinDatos={nuevo || r.facturado === 0}>
            <Indicadores
              items={[
                { label: "Facturado", valor: formatCOP(r.facturado) },
                { label: "Recaudado", valor: formatCOP(r.recaudado) },
                { label: "Recaudo", valor: pct(r.recaudado, r.facturado), destacado: true },
              ]}
            />
          </Seccion>

          <Seccion id="cartera" titulo={`Cartera y mora al ${fechaCorta(AHORA)}`} sinDatos={nuevo}>
            <Indicadores
              items={[
                { label: "Unidades al día", valor: `${100 - pUna - pDos} %` },
                { label: "Saldo en mora", valor: formatCOP(a.saldoMora) },
                { label: "1 cuota vencida", valor: plural(a.una, "unidad", "unidades"), nota: `${pUna} % del conjunto` },
                { label: "2 o más cuotas vencidas", valor: plural(a.dosOMas, "unidad", "unidades"), nota: `${pDos} % del conjunto` },
              ]}
            />
            <p className="type-body-sm text-text-secondary">Sin nombres ni montos por unidad. La cartera por unidad no sale de aquí.</p>
          </Seccion>

          <Seccion id="pqrs" titulo="PQRS" sinDatos={nuevo || q.total === 0}>
            <Indicadores
              items={[
                { label: "Radicadas", valor: q.total },
                { label: "Respuesta promedio", valor: q.promedio === null ? "Sin respuestas" : plural(q.promedio, "día hábil", "días hábiles") },
                { label: "Sin respuesta", valor: q.sinRespuesta },
                { label: "Vencidas", valor: q.vencidas },
              ]}
            />
            <Desglose titulo="Por tipo" items={q.porCategoria.map((c) => ({ label: c.categoria, n: c.n }))} />
          </Seccion>

          <Seccion id="zonas" titulo="Zonas comunes" sinDatos={nuevo || z.every((x) => x.n === 0)}>
            <Desglose titulo="Reservas por zona" items={z.map((x) => ({ label: x.zona, n: x.n, texto: x.n === 1 ? "1 reserva" : `${x.n} reservas` }))} />
          </Seccion>

          <Seccion id="accesos" titulo="Accesos" sinDatos={nuevo || ac.meses === 0}>
            <Indicadores
              items={[
                { label: "Visitantes", valor: ac.visitantes.toLocaleString("es-CO") },
                { label: "Entradas de vehículos", valor: ac.vehiculos.toLocaleString("es-CO") },
                { label: "Encomiendas", valor: ac.encomiendas.toLocaleString("es-CO") },
              ]}
            />
          </Seccion>
        </>
      )}

      {enCurso && (
        <div className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card">
          <Progreso texto="Secciones del PDF" actual={hechas} total={SECCIONES} />
          {lento && (
            <div className="flex flex-col gap-4 tablet:flex-row tablet:items-center tablet:justify-between">
              <p className="type-body-sm text-text-secondary">Sigue generándose.</p>
              <Button
                variant="ghost"
                onClick={() => {
                  parar();
                  setEnCurso(false);
                  setGenerando(false);
                  setLento(false);
                }}
              >
                Cancelar
              </Button>
            </div>
          )}
        </div>
      )}
      {/* E1: el error va sobre la barra de acciones y las notas se conservan. */}
      {fallo && <ErrorAccion que="generar el PDF" />}
      <ActionBar note="Las notas salen en el PDF debajo de su sección. Es un resumen de gestión y no reemplaza los estados financieros del contador.">
        <Button
          icon={DownloadSimple}
          loading={generando || enCurso}
          disabled={estado === "cargando" || rangoMalo}
          onClick={() => {
            parar();
            setGenerando(true);
            setEnCurso(true);
            setLento(false);
            setHechas(0);
            setListo(false);
            for (let i = 1; i <= SECCIONES; i++) relojes.current.push(setTimeout(() => setHechas(i), i * 240));
            relojes.current.push(setTimeout(() => setLento(true), LENTO_MS));
            relojes.current.push(
              setTimeout(() => {
                parar();
                setGenerando(false);
                setEnCurso(false);
                if (estado === "error-pdf" && !fallo) {
                  setFallo(true);
                  return;
                }
                setFallo(false);
                setListo(true);
              }, SECCIONES * 240 + 240),
            );
          }}
        >
          {fallo ? "Reintentar" : "Descargar PDF"}
        </Button>
      </ActionBar>
    </>
  );
}
