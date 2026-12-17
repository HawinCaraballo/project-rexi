"use client";

import { useMemo, type ReactNode } from "react";
import { Link } from "@/i18n/navigation";
import { ArrowRight, CalendarBlank, Car, ChatCircleText, CheckCircle, Clock, Package, Receipt, UsersThree, Wallet } from "@phosphor-icons/react";
import { Brillo, conBrillo } from "@/components/ui/Brillo";
import { AHORA, cartera, cuotas, unidades, visitasAdentro, type Pago } from "@/data";
import { useDemo } from "@/lib/demo/store";
import { cx, formatCOP } from "@/lib/format";
import { conMayuscula, nombrePeriodo } from "@/lib/fechas";
import { Banner } from "@/components/ui/Banner";
import { USE_DEMO_DATA } from "@/lib/constants";
import { AvisoEstructura } from "@/modules/residential/components/AvisoEstructura";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { EmptyState, Skeleton } from "@/components/ui/DataTable";
import { TiempoAgotado } from "@/components/ui/Estados";
import { Tag } from "@/components/ui/Status";
import { DIAS_ALERTA, atrasado } from "../../../administradora/cuotas/comprobantes/datos";
import { pendiente, plazo, pqrsIniciales } from "../../../residente/pqrs/datos";
import { HOY, activa, fechaDia, reservasIniciales, textoBloque, zonaPorId } from "../../../residente/reservas/datos";
import { porEntregar } from "../../../porteria/encomiendas/datos";
import { deTurno } from "../../../administradora/porteria/datos";
import { estilo, type Variante } from "../../_marco/variantes";

const MESES = ["2026-10", "2026-11", "2026-12"];
const pct = (a: number, b: number) => (b ? Math.round((a / b) * 100) : 0);
const corto = (n: number) => `$ ${(n / 1_000_000).toLocaleString("es-CO", { maximumFractionDigits: 1 })} M`;
const DIA = 24 * 60 * 60 * 1000;
/** Supuesto: una encomienda pasa a «sin recoger» a los 3 días, cuando sale el recordatorio (F7a). */
const DIAS_ENCOMIENDA = 3;

/** Recaudo de un rango de meses con los pagos del almacén de la demo (misma cuenta que el informe de asamblea). */
function recaudo(pagos: Pago[], desde: string, hasta: string) {
  const enRango = (mes: string) => mes >= desde && mes <= hasta;
  const facturado = cuotas.filter((c) => c.estado === "enviada" && enRango(c.periodo)).reduce((s, c) => s + c.total, 0);
  const recaudado = pagos.filter((p) => p.estado === "aplicado" && enRango(p.fecha.slice(0, 7))).reduce((s, p) => s + p.monto, 0);
  return { facturado, recaudado };
}

/** Cartera al corte de hoy con los pagos del almacén de la demo. */
function antiguedad(pagos: Pago[]) {
  const c = cartera(pagos);
  const una = c.filter((r) => r.cuotasVencidas === 1).length;
  const dosOMas = c.filter((r) => r.cuotasVencidas >= 2).length;
  const saldoMora = c.filter((r) => r.cuotasVencidas > 0).reduce((s, r) => s + r.saldoPendiente, 0);
  return { total: unidades.length, una, dosOMas, saldoMora };
}

/** Esqueleto de una tarjeta mientras carga. */
function Esqueleto({ filas = 3 }: { filas?: number }) {
  return (
    <div aria-hidden className="flex flex-col gap-4">
      {Array.from({ length: filas }, (_, i) => (
        <Skeleton key={i} className={i === 0 ? "h-8 w-32" : "h-6 w-full"} />
      ))}
    </div>
  );
}

/** Una fila de «Por atender». Sin `href`, solo informa. */
export interface FilaAtender {
  label: string;
  n: number;
  href?: string;
  icon: typeof Receipt;
  alerta?: string;
}

/** Una de las «Próximas reservas»: el día (AAAA-MM-DD), zona, bloque y unidad, y si falta aprobarla. */
export interface ProximaReserva {
  id: string;
  dia: string;
  zona: string;
  bloque: string;
  unidad: string;
  porAprobar: boolean;
}

/**
 * Cifras del panel, de la demo o de la API. `porMes` va del mes más antiguo al actual (el último es `mes`); con `mora`,
 * es `null` mientras el conjunto no tenga cuotas («Aún no hay cuotas»). `deTurno` es `null` si no se sabe.
 */
export interface DatosPanel {
  mes: string;
  porMes: { mes: string; facturado: number; recaudado: number }[] | null;
  mora: { saldoMora: number; una: number; dosOMas: number } | null;
  todos: FilaAtender[];
  adentro: number;
  encomiendas: number;
  deTurno: string | null;
  proximas: ProximaReserva[];
}

/** «Diciembre» a partir de 2026-12. */
const nombreMes = (mes: string) => nombrePeriodo(mes).replace(/ de \d{4}$/, "");

/**
 * Panel de inicio de la administradora: lo que pasó con la plata, lo que está por atender y lo que pasa hoy. Con `datos`,
 * las cifras de la API; sin ellos, las de la demo.
 *
 * `estado` (barra del prototipo):
 * - normal: con datos.
 * - cargando: esqueleto en cada tarjeta.
 * - nuevo: conjunto sin cuotas todavía, con «Generar cuotas».
 * - error: falla una sola tarjeta (Recaudo por mes) y las demás se ven.
 * - nada: «Por atender» vacío, dentro de su caja.
 * - estructura: aviso fijo de estructura incompleta.
 * - tiempo-agotado: la consulta tardó demasiado.
 */
export function PanelInicio({
  variante,
  real,
  estado = "normal",
  datos,
  saludo: saludoApi,
  error,
}: {
  variante: Variante;
  real?: boolean;
  estado?: string;
  /** Cifras de la API. */
  datos?: DatosPanel;
  /** Fecha y saludo de la API (la demo usa su día fijo y «Carolina»). */
  saludo?: ReactNode;
  /** Error de la API: se muestra en lugar de las tarjetas. */
  error?: ReactNode;
}) {
  const e = estilo[variante];
  const b = variante === "b";
  const cargando = estado === "cargando";
  const nuevo = estado === "nuevo";
  const aqui = real ? "/administradora" : `/direccion/${variante}/administradora`;
  // Almacén de la demo: pagos, vehículos, visitas y encomiendas cambian con lo que hacen los otros perfiles.
  const demo = useDemo();
  const demoDatos = useMemo<DatosPanel>(() => {
    const comprobantesPorValidar = demo.pagos.filter((p) => p.estado === "en_validacion");
    const atrasados = comprobantesPorValidar.filter(atrasado).length;
    const sinEntregar = porEntregar(demo.encomiendas);
    const sinRecoger = sinEntregar.filter((x) => new Date(AHORA).getTime() - new Date(x.llego).getTime() > DIAS_ENCOMIENDA * DIA).length;
    const adentro = visitasAdentro(AHORA, demo.visitas);
    const vencidasAdentro = adentro.filter((v) => v.vencida).length;
    const sinRespuesta = pqrsIniciales.filter(pendiente);
    const vencidas = sinRespuesta.filter((p) => plazo(p).estado === "vencida").length;
    const reservasPorAprobar = reservasIniciales.filter((r) => r.estado === "pendiente" && r.dia >= HOY);
    // En el producto el panel enlaza a las pantallas reales; en la comparación A/B, a sus copias.
    const comprobantes = real ? "/administradora/cuotas/comprobantes" : `/direccion/${variante}/administradora/comprobantes`;
    /*
     * Supuesto: «Visitas sin salida» y «Encomiendas sin recoger» solo informan. Las resuelve portería y la
     * administradora no tiene pantalla propia para ellas en el MVP, así que esas filas no llevan enlace.
     */
    return {
      mes: "2026-12",
      porMes: MESES.map((m) => ({ mes: m, ...recaudo(demo.pagos, m, m) })),
      mora: antiguedad(demo.pagos),
      todos: [
        { label: "Comprobantes por validar", n: comprobantesPorValidar.length, href: comprobantes, icon: Receipt, alerta: atrasados ? `${atrasados} con más de ${DIAS_ALERTA} días` : undefined },
        { label: "PQRS sin respuesta", n: sinRespuesta.length, href: "/administradora/pqrs", icon: ChatCircleText, alerta: vencidas ? `${vencidas} vencida${vencidas === 1 ? "" : "s"}` : undefined },
        { label: "Vehículos por aprobar", n: demo.vehiculos.filter((v) => v.estado === "por_aprobar").length, href: "/administradora/vehiculos", icon: Car },
        { label: "Reservas por aprobar", n: reservasPorAprobar.length, href: "/administradora/reservas", icon: CalendarBlank },
        { label: "Visitas sin salida", n: vencidasAdentro, icon: Clock, alerta: "Horario vencido" },
        { label: "Encomiendas sin recoger", n: sinRecoger, icon: Package, alerta: `Más de ${DIAS_ENCOMIENDA} días` },
      ],
      adentro: nuevo ? 0 : adentro.length,
      encomiendas: nuevo ? 0 : sinEntregar.length,
      deTurno: deTurno.nombre.split(" ").slice(0, 2).join(" "),
      proximas: nuevo
        ? []
        : reservasIniciales
            .filter((r) => activa(r) && r.dia >= HOY)
            .toSorted((a, b) => a.dia.localeCompare(b.dia) || a.hora - b.hora)
            .slice(0, 4)
            .map((r) => {
              const z = zonaPorId(r.zonaId)!;
              return { id: r.id, dia: r.dia, zona: z.nombre, bloque: textoBloque(z, r.hora), unidad: r.unidadId, porAprobar: r.estado === "pendiente" };
            }),
    };
  }, [demo, nuevo, real, variante]);
  const d = datos ?? demoDatos;
  const { mes, porMes, mora, proximas } = d;
  // Sin cuotas todavía: en la demo, el escenario «Conjunto nuevo»; con la API, cuando no hay cuotas enviadas.
  const sinCuotas = nuevo || !porMes || !mora;
  const actual = porMes?.at(-1) ?? { facturado: 0, recaudado: 0 };
  const tope = Math.max(...(porMes ?? []).map((m) => m.facturado));
  const unidadesMora = mora ? mora.una + mora.dosOMas : 0;
  // Solo lo que tiene algo pendiente. Con «Nada por atender» y en un conjunto nuevo la caja queda vacía.
  const pendientes = estado === "nada" || nuevo ? [] : d.todos.filter((p) => p.n > 0);

  const hoy = conMayuscula(new Date(AHORA).toLocaleDateString("es-CO", { weekday: "long", day: "numeric", month: "long", timeZone: "America/Bogota" }));

  const saludo = saludoApi ?? (
    <div className="flex flex-col gap-1">
      <p className="type-body-sm text-text-secondary">{hoy}</p>
      <h1 className="type-title-1">Buenos días, Carolina</h1>
    </div>
  );

  if (error)
    return (
      <>
        {saludo}
        {real && !USE_DEMO_DATA && <AvisoEstructura />}
        {error}
      </>
    );

  if (estado === "tiempo-agotado")
    return (
      <>
        {saludo}
        <TiempoAgotado reintentar={aqui} />
      </>
    );

  return (
    <>
      {saludo}

      {/* Aviso fijo: se queda en el panel mientras falte algo para generar cuotas. */}
      {real && !USE_DEMO_DATA && <AvisoEstructura />}
      {estado === "estructura" && (
        <Banner
          tone="warning"
          action={
            <ButtonLink href="/administradora/conjuntos/datos" size="sm" variant="secondary">
              Completar
            </ButtonLink>
          }
        >
          <span className="font-medium">Estructura incompleta:</span> Falta el presupuesto anual. Sin él no se pueden generar cuotas.
        </Banner>
      )}

      {/* Indicadores del mes: solo las cifras que no se repiten. Los conteos de pendientes viven en «Por atender». */}
      {sinCuotas ? (
        <section aria-label={`Indicadores de ${nombreMes(mes)}`} className={cx("px-card py-12", e.tarjeta)}>
          <EmptyState
            title="Aún no hay cuotas"
            description="El recaudo y la cartera aparecen cuando generes las primeras."
            action={<ButtonLink href="/administradora/cuotas/generar">Generar cuotas</ButtonLink>}
          />
        </section>
      ) : (
        <section aria-label={`Indicadores de ${nombreMes(mes)}`} aria-busy={cargando || undefined} className="grid grid-cols-1 gap-4 tablet:grid-cols-2">
          <article data-surface={b && !cargando ? "dark" : undefined} className={cx("flex flex-col gap-3 p-card", b && !cargando ? "rounded-lg bg-primary text-on-primary" : e.tarjeta, b && !cargando && conBrillo)}>
            {/* La tarjeta destacada de la pantalla (una sola): azul noche con Brillo. */}
            {b && !cargando && <Brillo />}
            <h2 className={cx("type-label", b && !cargando ? "text-on-primary/80" : "text-text-secondary")}>Recaudo de {nombreMes(mes)}</h2>
            {cargando ? (
              <Esqueleto filas={2} />
            ) : (
              <>
                <p className="type-display tabular-nums">{pct(actual.recaudado, actual.facturado)} %</p>
                <div aria-hidden className={cx("h-2 overflow-hidden rounded-full", b ? "bg-white/20" : "bg-surface-subtle")}>
                  <div className={cx("h-full rounded-full", b ? "bg-secondary-tint" : "bg-secondary")} style={{ width: `${pct(actual.recaudado, actual.facturado)}%` }} />
                </div>
                <p className={cx("type-body-sm tabular-nums", b ? "text-on-primary/80" : "text-text-secondary")}>
                  {formatCOP(actual.recaudado)} de {formatCOP(actual.facturado)}
                </p>
              </>
            )}
          </article>
          <dl className={cx("flex flex-col gap-3 p-card", e.tarjeta)}>
            <dt className="flex items-center gap-3 type-label text-text-secondary">
              <span aria-hidden className="flex size-10 shrink-0 items-center justify-center rounded-md bg-primary-tint text-primary">
                <Wallet size={24} />
              </span>
              Cartera en mora
            </dt>
            {cargando ? (
              <dd>
                <Esqueleto filas={2} />
              </dd>
            ) : (
              <>
                <dd className="type-display tabular-nums">{formatCOP(mora!.saldoMora)}</dd>
                <dd className="type-body-sm text-text-secondary">
                  {unidadesMora} unidades, {mora!.dosOMas} con dos cuotas o más.
                </dd>
              </>
            )}
          </dl>
        </section>
      )}
      {cargando && <span className="sr-only">Cargando el panel</span>}

      <div className="grid grid-cols-1 items-start gap-6 desktop:grid-cols-12">
        {/* Recaudo por mes. En un conjunto nuevo no se muestra: la tarjeta de arriba ya lo dice. */}
        {!sinCuotas && (
          <section aria-labelledby="t-recaudo" className={cx("flex flex-col gap-6 p-card desktop:col-span-8", e.tarjeta)}>
            <div className="flex flex-wrap items-center justify-between gap-4">
              <h2 id="t-recaudo" className="type-title-3">
                Recaudo por mes
              </h2>
              {estado !== "error" && !cargando && (
                <p className="flex items-center gap-4 type-caption text-text-secondary">
                  <span className="flex items-center gap-2">
                    <span aria-hidden className="size-3 rounded-sm bg-border-control" />
                    Facturado
                  </span>
                  <span className="flex items-center gap-2">
                    <span aria-hidden className="size-3 rounded-sm bg-primary" />
                    Recaudado
                  </span>
                </p>
              )}
            </div>
            {cargando ? (
              <Esqueleto />
            ) : estado === "error" ? (
              // Error por tarjeta: solo esta falla, las demás se ven.
              <Banner
                tone="error"
                action={
                  <ButtonLink href={aqui} size="sm" variant="secondary">
                    Reintentar
                  </ButtonLink>
                }
              >
                No se pudo cargar el recaudo.
              </Banner>
            ) : (
              <ul className="flex flex-col gap-5">
                {porMes!.map((m) => (
                  <li key={m.mes} className="grid grid-cols-[96px_minmax(0,1fr)] items-center gap-4 tablet:grid-cols-[128px_minmax(0,1fr)_96px]">
                    <span className="type-body-sm text-text-secondary">{nombreMes(m.mes)}</span>
                    <span className="relative h-8">
                      <span aria-hidden className="absolute inset-y-0 left-0 rounded-md bg-border-control" style={{ width: `${pct(m.facturado, tope)}%` }} />
                      <span aria-hidden className="absolute inset-y-0 left-0 rounded-md bg-primary" style={{ width: `${pct(m.recaudado, tope)}%` }} />
                      <span className="sr-only">
                        {formatCOP(m.recaudado)} de {formatCOP(m.facturado)}
                      </span>
                    </span>
                    <span className="col-start-2 type-label tabular-nums tablet:col-start-3 tablet:text-right">
                      {pct(m.recaudado, m.facturado)} %<span className="ml-2 font-normal text-text-secondary tablet:hidden">{corto(m.recaudado)}</span>
                    </span>
                  </li>
                ))}
              </ul>
            )}
          </section>
        )}

        {/* Por atender */}
        <section aria-labelledby="t-atender" className={cx("flex flex-col gap-2 p-card", sinCuotas ? "desktop:col-span-6" : "desktop:col-span-4", e.tarjeta)}>
          <h2 id="t-atender" className="pb-2 type-title-3">
            Por atender
          </h2>
          {cargando ? (
            <Esqueleto filas={4} />
          ) : pendientes.length === 0 ? (
            // Vacío dentro de su caja.
            <p className="flex min-h-14 items-center gap-3 type-body text-text-secondary">
              <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
              Nada por atender
            </p>
          ) : (
            <ul className="flex flex-col">
              {pendientes.map((p) => {
                const Icono = p.icon;
                const contenido = (
                  <>
                    <Icono size={20} aria-hidden className="shrink-0 text-text-secondary" />
                    <span className="flex min-w-0 flex-1 flex-wrap items-center gap-x-2 type-body">
                      {p.label}
                      {p.alerta && <span className="type-body-sm font-medium text-danger">{p.alerta}</span>}
                    </span>
                    <span className="type-label tabular-nums">{p.n}</span>
                  </>
                );
                return (
                  <li key={p.label} className="border-b-2 border-divider last:border-0">
                    {p.href ? (
                      <Link href={p.href} className="group -mx-2 flex min-h-14 items-center gap-3 rounded-md px-2 hover:bg-surface-hover active:bg-primary-tint">
                        {contenido}
                        <ArrowRight size={16} aria-hidden className="text-text-tertiary group-hover:text-text" />
                      </Link>
                    ) : (
                      // Sin enlace: el número queda alineado con el de las filas que sí tienen flecha.
                      <div className="flex min-h-14 items-center gap-3 pr-6">{contenido}</div>
                    )}
                  </li>
                );
              })}
            </ul>
          )}
        </section>

        {/* Hoy en portería */}
        <section aria-labelledby="t-porteria" className={cx("flex flex-col gap-4 p-card", sinCuotas ? "desktop:col-span-6" : "desktop:col-span-4", e.tarjeta)}>
          <h2 id="t-porteria" className="type-title-3">
            Hoy en portería
          </h2>
          {cargando ? (
            <Esqueleto filas={2} />
          ) : (
            <>
              <dl className="grid grid-cols-2 gap-4">
                <div className="flex flex-col gap-1">
                  <dt className="flex items-center gap-2 type-caption text-text-tertiary">
                    <UsersThree size={16} aria-hidden />
                    Visitantes adentro
                  </dt>
                  <dd className="type-title-2 tabular-nums">{d.adentro}</dd>
                </div>
                <div className="flex flex-col gap-1">
                  <dt className="flex items-center gap-2 type-caption text-text-tertiary">
                    <Package size={16} aria-hidden />
                    Encomiendas
                  </dt>
                  <dd className="type-title-2 tabular-nums">{d.encomiendas}</dd>
                </div>
              </dl>
              {d.deTurno && <p className="type-body-sm text-text-secondary">De turno: {d.deTurno}</p>}
            </>
          )}
        </section>

        {/* Próximas reservas */}
        <section aria-labelledby="t-reservas" className={cx("flex flex-col gap-2 p-card", sinCuotas ? "desktop:col-span-12" : "desktop:col-span-8", e.tarjeta)}>
          <div className="flex items-center justify-between gap-4 pb-2">
            <h2 id="t-reservas" className="type-title-3">
              Próximas reservas
            </h2>
            {proximas.length > 0 && (
              <Link href="/administradora/reservas" className="inline-flex min-h-target items-center gap-1 rounded-md px-2 type-label text-primary hover:bg-surface-hover">
                Ver calendario
                <ArrowRight size={16} aria-hidden />
              </Link>
            )}
          </div>
          {cargando ? (
            <Esqueleto filas={4} />
          ) : proximas.length === 0 ? (
            <p className="flex min-h-14 items-center type-body text-text-secondary">Sin reservas próximas</p>
          ) : (
            <ul className="flex flex-col">
              {proximas.map((r) => (
                <li key={r.id} className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-4 gap-y-1 border-b-2 border-divider py-3 last:border-0 tablet:grid-cols-[160px_minmax(0,1fr)_auto]">
                  <span className="type-label">{fechaDia(r.dia)}</span>
                  <span className="row-start-2 type-body-sm text-text-secondary tablet:row-start-auto">
                    <span className="whitespace-nowrap">{r.zona}</span> | <span className="whitespace-nowrap">{r.bloque}</span> | <span className="whitespace-nowrap">{r.unidad}</span>
                  </span>
                  <span className="row-span-2 type-body-sm tablet:row-span-1">{r.porAprobar ? <Tag tone="aviso">Por aprobar</Tag> : <Tag>Confirmada</Tag>}</span>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </>
  );
}
