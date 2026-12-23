"use client";

import { iconoDeMedio } from "@/components/ui/iconos";
import { ChoiceTile } from "@/components/ui/ChoiceTile";
import { useMemo, useState, type ReactNode } from "react";
import { FilePdf, Plus, Receipt } from "@phosphor-icons/react";
import { AHORA, conjunto, cuotas, pagos as pagosEjemplo, pagosDeUnidad, residentePrincipal, resumenCuenta, saldoPorCuota, unidades, type MedioPago, type Pago } from "@/data";
import { actualizarDemo, idDemo, useDemo } from "@/lib/demo/store";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Combobox } from "@/components/ui/Combobox";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { Field, MoneyField, TextArea, FieldNote } from "@/components/ui/Field";
import { StatusTip } from "@/components/ui/StatusTip";
import { CifraQueCambia } from "@/components/ui/Movimiento";
import { formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { aStatus } from "@/app/_wireframes/estados";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { USE_DEMO_DATA } from "@/lib/constants";
import { DetalleCuota } from "@/modules/finance/components/DetalleCuota";
import { EstadoDeCuentaApi } from "./EstadoDeCuentaApi";

const estadoPago: Record<Pago["estado"], string> = { aplicado: "Aplicado", en_validacion: "En validación", rechazado: "Rechazado", anulado: "Anulado" };
export const medios: Record<MedioPago, string> = { transferencia: "Transferencia", consignacion: "Consignación", efectivo: "Efectivo" };
const medioDe = (p: Pago) => (p.origen === "pasarela" ? "Pago en línea" : medios[p.medio]);
const HOY = AHORA.slice(0, 10);
const PATH = "/administradora/cuotas/estado-de-cuenta";

type Cuota = ReturnType<typeof saldoPorCuota>[number];
const colCuotas: Column<Cuota>[] = [
  { key: "periodo", header: "Cuota", mobile: "title", render: (d) => nombrePeriodo(d.cuota.periodo) },
  { key: "limite", header: "Fecha límite", render: (d) => fechaCorta(d.cuota.fechaLimite) },
  { key: "total", header: "Valor", numeric: true, emphasis: true, render: (d) => formatCOP(d.cuota.total) },
  {
    key: "pendiente",
    header: "Pendiente",
    numeric: true,
    render: (d) => (d.pendiente > 0 && d.cuota.fechaLimite < HOY ? <span className="font-medium text-danger">{formatCOP(d.pendiente)} vencido</span> : formatCOP(d.pendiente)),
  },
];

/** Con API, el estado de cuenta de las unidades del conjunto activo; sin ella, la demo con sus escenarios. */
export function EstadoDeCuenta(props: { estado: string; unidadInicial?: string }) {
  return USE_DEMO_DATA ? <EstadoDeCuentaDemo {...props} /> : <EstadoDeCuentaApi unidadInicial={props.unidadInicial} />;
}

function EstadoDeCuentaDemo({ estado, unidadInicial }: { estado: string; unidadInicial?: string }) {
  // Escenario «Anulación que devuelve la mora»: unidad al día con el diálogo abierto sobre su pago de Noviembre (vencido).
  const mora = estado === "anular-mora";
  const [unidad, setUnidad] = useState(mora ? "A-103" : (unidadInicial ?? "B-503"));
  // Almacén de la demo: registrar y anular escriben en `pagos` y lo ven el residente y los comprobantes.
  // El escenario «Anulación que devuelve la mora» trabaja sobre una copia local de los datos de ejemplo.
  const demo = useDemo();
  const usarDemo = !mora;
  const [local, setLocal] = useState<Pago[]>(pagosEjemplo);
  const todos = usarDemo ? demo.pagos : local;
  const escribir = (f: (l: Pago[]) => Pago[]) => (usarDemo ? actualizarDemo((d) => ({ ...d, pagos: f(d.pagos) })) : setLocal(f));
  const [registrar, setRegistrar] = useState(false);
  const [anulando, setAnulando] = useState<Pago | null>(() => (mora ? (pagosDeUnidad("A-103").find((p) => p.estado === "aplicado" && p.cuotaIds.some((id) => id.includes("2026-11"))) ?? null) : null));
  const [viendo, setViendo] = useState<Cuota | null>(null);
  const [recibo, setRecibo] = useState<Pago | null>(null);
  const [resultado, setResultado] = useState<string | null>(null);
  // E1: con «Error al ejecutar», el primer intento de registrar y el de anular fallan; el diálogo sigue abierto.
  const [fallas, setFallas] = useState({ registrar: estado === "error-accion", anular: estado === "error-accion" });
  const intentar = (que: "registrar" | "anular") => {
    if (!fallas[que]) return true;
    setFallas((f) => ({ ...f, [que]: false }));
    return false;
  };

  const base = useMemo(() => resumenCuenta(unidad, AHORA, todos), [unidad, todos]);
  const porCuota = useMemo(() => saldoPorCuota(unidad, todos), [unidad, todos]);
  const lista = useMemo(() => pagosDeUnidad(unidad, todos).toSorted((a, b) => b.fecha.localeCompare(a.fecha)), [unidad, todos]);
  const pendiente = base.saldoPendiente;
  const favor = base.saldoAFavor;
  const estadoCuenta = base.estado;
  const r = residentePrincipal(unidad);

  /**
   * Supuesto: anular devuelve la mora si el pago cubría una cuota ya vencida (o, si no se aplicó a una cuota,
   * si la unidad tiene cuotas vencidas) y hoy la unidad no está en mora.
   */
  const devuelveMora = (p: Pago) => {
    if (estadoCuenta === "en_mora") return false;
    const vencidas = porCuota.filter((d) => d.cuota.fechaLimite < HOY);
    return p.cuotaIds.length ? vencidas.some((d) => p.cuotaIds.includes(d.cuota.id)) : vencidas.length > 0;
  };

  const colPagos: Column<Pago>[] = [
    { key: "fecha", header: "Fecha", mobile: "title", render: (p) => fechaCorta(p.fecha) },
    {
      key: "estado",
      header: "Estado",
      mobile: "status",
      render: (p) => estadoPago[p.estado],
    },
    { key: "medio", header: "Medio", render: medioDe },
    { key: "ref", header: "Referencia", render: (p) => p.referencia },
    { key: "monto", header: "Monto", numeric: true, emphasis: true, render: (p) => <span className={p.estado === "anulado" ? "line-through" : undefined}>{formatCOP(p.monto)}</span> },
    // El motivo va en su propia columna: cada celda queda de una línea y todas las filas del mismo alto.
    { key: "detalle", header: "Detalle", wide: true, render: (p) => p.motivo ?? "" },
  ];

  const titulo = (aside?: ReactNode) => (
    <PageTitle title="Estado de cuenta" description="Registra pagos recibidos directamente, anula los registrados por error y descarga el paz y salvo." aside={aside} />
  );
  if (estado === "error")
    return (
      <>
        {titulo()}
        <Banner tone="error" action={<ButtonLink href={PATH} size="sm" variant="secondary">Reintentar</ButtonLink>}>No se pudo cargar el estado de cuenta. Revisa la conexión e intenta de nuevo.</Banner>
      </>
    );
  if (estado === "tiempo-agotado")
    return (
      <>
        {titulo()}
        <TiempoAgotado reintentar={PATH} />
      </>
    );

  return (
    <>
      {/* «Registrar pago» arriba, en el encabezado, como la acción principal de las demás pantallas. */}
      {titulo(
        <ButtonGroup align="end">
          <Button icon={Plus} onClick={() => setRegistrar(true)} block>
            Registrar pago
          </Button>
          {pendiente === 0 && estado !== "vacio" && (
            <Button variant="secondary" icon={FilePdf} block>
              Paz y salvo
            </Button>
          )}
        </ButtonGroup>,
      )}
    <div className="flex flex-col gap-8">
      <div className="flex flex-col gap-4 tablet:flex-row tablet:items-end tablet:justify-between">
        <Combobox
          label="Unidad"
          className="tablet:w-80"
          value={unidad}
          onChange={(v) => {
            setUnidad(v);
            setResultado(null);
          }}
          options={unidades.map((u) => ({ value: u.id, label: u.id, hint: residentePrincipal(u.id).nombre }))}
        />

      </div>

      {estado === "cargando" ? (
        <Panel>
          <div aria-busy="true" className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
            <span className="sr-only">Cargando el estado de cuenta</span>
            {[0, 1, 2, 3].map((i) => (
              <Skeleton key={i} className="h-12 w-32" />
            ))}
          </div>
        </Panel>
      ) : estado !== "vacio" ? (
        <Panel>
          <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
            <Datum label="Saldo pendiente" strong numeric>
              {/* K4: al registrar o anular un pago, la cifra nueva entra con 4 px de desplazamiento. */}
              <CifraQueCambia valor={formatCOP(pendiente)} />
            </Datum>
            <div className="flex flex-col gap-1">
              <dt className="type-caption text-text-tertiary">Estado</dt>
              <dd>
                <StatusTip value={aStatus[estadoCuenta]} />
              </dd>
            </div>
            <Datum label="Saldo a favor" numeric>{formatCOP(favor)}</Datum>
            <Datum label="Propietario">{r.nombre}</Datum>
          </dl>
        </Panel>
      ) : null}

      {resultado && <Banner tone="info" live>{resultado}</Banner>}
      {base.bloqueosActivos && pendiente > 0 && <Banner tone="warning">Bloqueos por mora activos: Reservas de zonas comunes. Se quitan cuando la unidad quede al día.</Banner>}
      {base.bloqueosSuspendidos && <Banner tone="warning">Hay un comprobante en validación. Los bloqueos por mora están suspendidos hasta que lo valides o lo rechaces.</Banner>}

      <section className="flex flex-col gap-4">
        <h2 className="type-title-3">Cuotas</h2>
        <DataTable pageSize={20}
          caption={`Cuotas de ${unidad}`}
          columns={colCuotas}
          rows={estado === "vacio" ? [] : porCuota.toReversed()}
          loading={estado === "cargando"}
          rowKey={(d) => d.cuota.id}
          actions={(d) => (
            <Button size="sm" variant="ghost" onClick={() => setViendo(d)}>
              Ver <span className="sr-only">{nombrePeriodo(d.cuota.periodo)}</span>
            </Button>
          )}
          empty={<EmptyState title="Esta unidad aún no tiene cuotas" description="Aparecen cuando se generen las del próximo mes." />}
        />
      </section>

      <section className="flex flex-col gap-4">
        <h2 className="type-title-3">Pagos</h2>
        <DataTable pageSize={20}
          caption={`Pagos de ${unidad}`}
          columns={colPagos}
          rows={estado === "vacio" ? [] : lista}
          loading={estado === "cargando"}
          rowKey={(p) => p.id}
          actions={(p) =>
            p.estado === "aplicado" ? (
              <div className="flex gap-2">
                <Button size="sm" variant="ghost" icon={Receipt} onClick={() => setRecibo(p)}>
                  Recibo <span className="sr-only">del pago del {fechaCorta(p.fecha)}</span>
                </Button>
                <Button size="sm" variant="ghost" onClick={() => setAnulando(p)}>
                  Anular <span className="sr-only">pago del {fechaCorta(p.fecha)}</span>
                </Button>
              </div>
            ) : null
          }
          empty={<EmptyState title="Sin pagos registrados" />}
        />
      </section>

      <RegistrarPago
        open={registrar}
        unidad={unidad}
        intentar={() => intentar("registrar")}
        onClose={() => setRegistrar(false)}
        onSave={(p) => {
          escribir((l) => [...l, p]);
          setRegistrar(false);
          const resto = pendiente - p.monto;
          setResultado(
            resto > 0
              ? `Abono de ${formatCOP(p.monto)} registrado. Queda un saldo de ${formatCOP(resto)}; se aplicó primero a intereses y luego a la cuota más antigua. Recibo enviado al residente.`
              : resto === 0
                ? `Pago de ${formatCOP(p.monto)} registrado. ${unidad} quedó al día y se quitaron los bloqueos por mora. Recibo enviado al residente.`
                : `Pago de ${formatCOP(p.monto)} registrado. Quedó un saldo a favor de ${formatCOP(-resto)} para la próxima cuota. Recibo enviado al residente.`,
          );
        }}
      />

      <DetalleCuota fila={viendo} onClose={() => setViendo(null)} />

      <Recibo pago={recibo} propietario={r.nombre} onClose={() => setRecibo(null)} />

      <AnularPago
        pago={anulando}
        unidad={unidad}
        devuelveMora={anulando ? devuelveMora(anulando) : false}
        intentar={() => intentar("anular")}
        onClose={() => setAnulando(null)}
        onSave={(motivo) => {
          const p = anulando!;
          const mora = devuelveMora(p);
          escribir((l) => l.map((x) => (x.id === p.id ? { ...x, estado: "anulado", motivo } : x)));
          setAnulando(null);
          setResultado(
            mora
              ? `Pago del ${fechaCorta(p.fecha)} anulado. ${unidad} volvió a quedar en mora: Los bloqueos por mora volvieron y le avisamos al residente.`
              : `Pago del ${fechaCorta(p.fecha)} anulado. El saldo se recalculó y el pago queda en el historial.`,
          );
        }}
      />
    </div>
    </>
  );
}

export function RegistrarPago({
  open,
  unidad,
  intentar = () => true,
  hoy = HOY,
  onClose,
  onSave,
}: {
  open: boolean;
  unidad: string;
  /** E1 (demo): false simula que el servidor falló. */
  intentar?: () => boolean;
  /** Fecha del pago por defecto (yyyy-mm-dd); la demo usa su día fijo. */
  hoy?: string;
  onClose: () => void;
  /** Con API devuelve una promesa: false muestra el error y deja el diálogo abierto; un texto se muestra como aviso. */
  onSave: (p: Pago) => void | Promise<boolean | string>;
}) {
  const [err, setErr] = useState<Record<string, string | undefined>>({});
  const [fallo, setFallo] = useState(false);
  const [aviso, setAviso] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);
  return (
    <Dialog
      footer={
        <>
        <Button type="submit" form="form-pago" loading={enviando}>Registrar pago</Button>
        <DialogClose asChild>
          <Button variant="ghost">Cancelar</Button>
        </DialogClose>
        </>
      } open={open} onOpenChange={(o) => !o && (setErr({}), setFallo(false), setAviso(null), onClose())} title={`Registrar pago de ${unidad}`} description="Pago recibido directamente: Consignación, transferencia o efectivo.">
      <form
          id="form-pago"
        noValidate
        className="flex flex-col gap-6"
        onSubmit={(e) => {
          e.preventDefault();
          const d = new FormData(e.currentTarget);
          const monto = Number(String(d.get("monto")).replace(/\D/g, ""));
          const fecha = String(d.get("fecha"));
          const medio = d.get("medio") as MedioPago | null;
          const next = { monto: monto > 0 ? undefined : "Escribe el monto", fecha: fecha ? undefined : "Elige la fecha", medio: medio ? undefined : "Elige el medio" };
          setErr(next);
          const primero = (["monto", "fecha", "medio"] as const).find((k) => next[k]);
          if (primero) {
            (e.currentTarget.querySelector(`[name="${primero}"]`) as HTMLElement | null)?.focus();
            return;
          }
          if (!intentar()) return setFallo(true);
          setFallo(false);
          setAviso(null);
          const r = onSave({ id: idDemo("pago"), unidadId: unidad, cuotaIds: [], monto, fecha, medio: medio!, referencia: String(d.get("referencia")) || "Sin referencia", origen: "registro_administradora", estado: "aplicado" });
          if (r instanceof Promise) {
            setEnviando(true);
            r.then((ok) => {
              setEnviando(false);
              setFallo(ok === false);
              setAviso(typeof ok === "string" ? ok : null);
            });
          }
        }}
      >
        <MoneyField label="Monto" name="monto" error={err.monto} required autoFocus className="max-w-filter" />
        <Field label="Fecha de pago" name="fecha" type="date" defaultValue={hoy} error={err.fecha} required className="max-w-filter" />
        <fieldset className="flex flex-col gap-2" aria-describedby={err.medio ? "medio-error" : undefined}>
          <legend className="mb-2 type-label">
            Medio <span aria-hidden className="text-danger">*</span>
          </legend>
          <div className="grid grid-cols-1 gap-2 tablet:grid-cols-3">
            {(Object.keys(medios) as MedioPago[]).map((m) => (
              <ChoiceTile key={m} name="medio" value={m} label={medios[m]} icon={iconoDeMedio(m)} />
            ))}
          </div>
          <FieldNote id="medio-error" error={err.medio} />
        </fieldset>
        <Field label="Referencia" name="referencia" help="Número de la transacción o del recibo de caja" className="max-w-reading" />
        {aviso && <Banner tone="warning">{aviso}</Banner>}
        {fallo && <ErrorAccion que="registrar el pago" />}
      </form>
    </Dialog>
  );
}

export function AnularPago({
  pago,
  unidad,
  devuelveMora,
  intentar = () => true,
  onClose,
  onSave,
}: {
  pago: Pick<Pago, "monto" | "fecha"> | null;
  unidad: string;
  devuelveMora: boolean;
  /** E1 (demo): false simula que el servidor falló. */
  intentar?: () => boolean;
  onClose: () => void;
  /** Con API devuelve una promesa: false muestra el error y deja el diálogo abierto. */
  onSave: (motivo: string) => void | Promise<boolean>;
}) {
  const [err, setErr] = useState<string>();
  const [fallo, setFallo] = useState(false);
  const [enviando, setEnviando] = useState(false);
  return (
    <Dialog
      footer={
        <>
        <Button type="submit" form="form-anular" variant="danger" loading={enviando}>
          Anular pago
        </Button>
        <DialogClose asChild>
          <Button variant="ghost">Cancelar</Button>
        </DialogClose>
        </>
      }
      open={Boolean(pago)}
      onOpenChange={(o) => !o && (setErr(undefined), setFallo(false), onClose())}
      title="¿Anular este pago?"
      description={pago ? `${formatCOP(pago.monto)} del ${fechaCorta(pago.fecha)}. No se borra: Queda en el historial con el motivo.` : undefined}
    >
      {pago && (
        <form
          id="form-anular"
          noValidate
          className="flex flex-col gap-6"
          onSubmit={(e) => {
            e.preventDefault();
            const motivo = String(new FormData(e.currentTarget).get("motivo")).trim();
            if (!motivo) {
              setErr("Escribe el motivo de la anulación");
              (e.currentTarget.elements.namedItem("motivo") as HTMLElement).focus();
              return;
            }
            setErr(undefined);
            if (!intentar()) return setFallo(true);
            setFallo(false);
            const r = onSave(motivo);
            if (r instanceof Promise) {
              setEnviando(true);
              r.then((ok) => {
                setEnviando(false);
                setFallo(!ok);
              });
            }
          }}
        >
          {devuelveMora && <Banner tone="warning">Al anularlo, {unidad} vuelve a quedar en mora: Vuelven los bloqueos por mora y le avisamos al residente.</Banner>}
          <TextArea label="Motivo" name="motivo" maxLength={200} error={err} required autoFocus />
          {fallo && <ErrorAccion que="anular el pago" />}
        </form>
      )}
    </Dialog>
  );
}

/** Número de recibo del wireframe: consecutivo derivado del id del pago. */
function numeroRecibo(p: Pago): string {
  const n = [...p.id].reduce((a, c) => (a * 31 + c.charCodeAt(0)) % 9000, 7) + 1000;
  return `RC-${n}`;
}

function Recibo({ pago, propietario, onClose }: { pago: Pago | null; propietario: string; onClose: () => void }) {
  const periodos = pago?.cuotaIds.map((id) => cuotas.find((c) => c.id === id)).filter((c) => c !== undefined) ?? [];
  return (
    <ReciboDialog
      numero={pago ? numeroRecibo(pago) : null}
      conjunto={conjunto.nombre}
      datos={
        pago && {
          unidad: pago.unidadId,
          propietario,
          fecha: pago.fecha,
          medio: medioDe(pago),
          referencia: pago.referencia,
          aplicadoA: periodos.map((c) => c.periodo),
          monto: pago.monto,
        }
      }
      onClose={onClose}
    />
  );
}

export interface DatosRecibo {
  unidad: string;
  propietario: string;
  fecha: string;
  medio: string;
  referencia: string;
  /** Periodos AAAA-MM; vacío = «Saldo de la unidad». */
  aplicadoA: string[];
  monto: number;
  /** Multas de las cuotas que cubre el pago; sin ellas no se muestra la línea. */
  multas?: { falta: string; valor: number }[];
}

/** Diálogo «Recibo» (CU-1.02.11-01). Con API recibe la descarga y el reenvío; en la demo los botones no hacen nada. */
export function ReciboDialog({
  numero,
  conjunto: nombreConjunto,
  datos,
  onClose,
  onDescargar,
  onReenviar,
  error,
}: {
  numero: string | null;
  conjunto: string;
  datos: DatosRecibo | null;
  onClose: () => void;
  onDescargar?: () => Promise<unknown>;
  onReenviar?: () => Promise<unknown>;
  error?: string | null;
}) {
  const [ocupado, setOcupado] = useState<"pdf" | "reenvio" | null>(null);
  const correr = (cual: "pdf" | "reenvio", f?: () => Promise<unknown>) => {
    if (!f) return;
    setOcupado(cual);
    void f().finally(() => setOcupado(null));
  };
  return (
    <Dialog
      open={Boolean(datos)}
      onOpenChange={(o) => !o && onClose()}
      title={numero ? `Recibo ${numero}` : "Recibo"}
      description={`${nombreConjunto}. Se envió al residente al aplicar el pago.`}
      footer={
        <>
          <Button icon={FilePdf} loading={ocupado === "pdf"} onClick={() => correr("pdf", onDescargar)}>
            Descargar PDF
          </Button>
          <Button variant="ghost" loading={ocupado === "reenvio"} onClick={() => correr("reenvio", onReenviar)}>
            Reenviar al residente
          </Button>
        </>
      }
    >
      {datos && (
        <div className="flex flex-col gap-4">
          {error && <Banner tone="error">{error}</Banner>}
          <dl className="grid grid-cols-2 gap-4">
            <Datum label="Unidad">{datos.unidad}</Datum>
            <Datum label="Propietario">{datos.propietario}</Datum>
            <Datum label="Fecha de pago">{fechaCorta(datos.fecha)}</Datum>
            <Datum label="Medio">{datos.medio}</Datum>
            <Datum label="Referencia">{datos.referencia}</Datum>
            <Datum label="Aplicado a">{datos.aplicadoA.length ? datos.aplicadoA.map(nombrePeriodo).join(", ") : "Saldo de la unidad"}</Datum>
            <Datum label="Monto" strong numeric>
              {formatCOP(datos.monto)}
            </Datum>
            {/* Igual que el PDF: la suma y cada falta con su valor. */}
            {datos.multas && datos.multas.length > 0 && (
              <Datum label="Multas" numeric>
                {formatCOP(datos.multas.reduce((s, m) => s + m.valor, 0))}
                {datos.multas.map((m, i) => (
                  <span key={i} className="block type-body-sm text-text-secondary">
                    {m.falta}: <span className="whitespace-nowrap">{formatCOP(m.valor)}</span>
                  </span>
                ))}
              </Datum>
            )}
          </dl>
        </div>
      )}
    </Dialog>
  );
}
