"use client";

import { useMemo, useState } from "react";
import { useTranslations } from "next-intl";
import { CheckCircle, CreditCard, FilePdf, UploadSimple } from "@phosphor-icons/react";
import { ErrorAccion, SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { AHORA, conjunto, cuotasDeUnidad, pagos as pagosEjemplo, pagosDeUnidad, residentePrincipal, resumenCuenta, saldoPorCuota, type Pago } from "@/data";
import { actualizarDemo, idDemo, useDemo } from "@/lib/demo/store";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Field, Select } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { StatusTip } from "@/components/ui/StatusTip";
import { Chulo, CifraQueCambia } from "@/components/ui/Movimiento";
import { cx, formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { aStatus } from "@/app/_wireframes/estados";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useRouter } from "@/i18n/navigation";
import { MiCuentaApi } from "./MiCuentaApi";
import { Datum } from "@/app/_wireframes/Shell";
import { Brillo, conBrillo } from "@/components/ui/Brillo";

const HOY = AHORA.slice(0, 10);
export type Fila = ReturnType<typeof saldoPorCuota>[number];

const columns: Column<Fila>[] = [
  { key: "periodo", header: "Cuota", mobile: "title", render: (d) => nombrePeriodo(d.cuota.periodo) },
  {
    key: "estado",
    header: "Estado",
    mobile: "status",
    render: (d) => (d.pendiente === 0 ? "Pagada" : d.cuota.fechaLimite < HOY ? "Vencida" : "Por pagar"),
  },
  { key: "limite", header: "Fecha límite", render: (d) => fechaCorta(d.cuota.fechaLimite) },
  { key: "valor", header: "Valor", numeric: true, emphasis: true, render: (d) => formatCOP(d.cuota.total) },
  // Pagada: no se repite «$ 0»; el estado ya lo dice.
  { key: "pendiente", header: "Pendiente", numeric: true, emphasis: true, render: (d) => (d.pendiente === 0 ? "" : formatCOP(d.pendiente)) },
];

/** Supuesto: pago de ejemplo que la administración anuló (B10). Monto, fecha y motivo inventados. */
const ANULADO = { monto: 380000, fecha: "2026-12-02", motivo: "El banco no confirmó la consignación" };

/** Con API, la cuenta de la unidad del residente que ingresó; sin ella, la demo con sus escenarios. */
export function MiCuenta(props: { unidad: string; estado: string; arrendatario?: boolean }) {
  return USE_DEMO_DATA ? <MiCuentaDemo {...props} /> : <MiCuentaApi />;
}

function MiCuentaDemo({ unidad, estado, arrendatario = false }: { unidad: string; estado: string; arrendatario?: boolean }) {
  const [subiendo, setSubiendo] = useState(false);
  const [viendo, setViendo] = useState<Fila | null>(null);
  const t = useTranslations("pagoEnLinea");
  const router = useRouter();
  const offline = estado === "sin-conexion";
  const [enviado, setEnviado] = useState<number | null>(null);
  // Almacén de la demo: en «Con datos» (y los estados de interacción) los pagos salen de ahí; los escenarios
  // «Pago anulado» y «Sin cuotas» siguen con los datos de ejemplo.
  const demo = useDemo();
  const anulado = estado === "anulado";
  const lista = anulado || estado === "vacio" ? pagosEjemplo : demo.pagos;
  const r = useMemo(() => resumenCuenta(unidad, AHORA, lista), [unidad, lista]);
  const filas = useMemo(() => saldoPorCuota(unidad, lista).toReversed(), [unidad, lista]);
  const pagos = useMemo(() => pagosDeUnidad(unidad, lista), [unidad, lista]);
  // Con el almacén, el pago enviado ya queda en `pagos`: si la administradora lo resuelve en otra pestaña, esta se entera.
  const guardaEnDemo = lista === demo.pagos;
  const enValidacion = (enviado !== null && !guardaEnDemo) || (r.estado === "pago_en_validacion" && !anulado);
  const validando = guardaEnDemo ? (pagos.findLast((p) => p.estado === "en_validacion")?.monto ?? 0) : (enviado ?? pagos.find((p) => p.estado === "en_validacion")?.monto ?? 0);
  // El rechazo solo se muestra si es lo último que pasó con sus comprobantes (si volvió a subir, manda el nuevo).
  const ultimoComprobante = pagos.findLast((p) => p.origen === "comprobante_residente");
  const rechazado = !enValidacion && ultimoComprobante?.estado === "rechazado" ? ultimoComprobante : undefined;
  const favorAplicado = cuotasDeUnidad(unidad).at(-1)?.saldoAFavorAplicado ?? 0;
  const proxima = filas.find((d) => d.pendiente > 0);
  const estadoVisible = enValidacion ? "en-validacion" : aStatus[r.estado];
  const { reglas } = conjunto;

  /** Sin pasarela en la demo: el pago queda aprobado y se va directo al resultado. */
  const pagarEnLinea = () => {
    const referencia = `RX-${idDemo("pago").replace(/\W/g, "").toUpperCase()}`;
    const pago: Pago = {
      id: idDemo("pago"),
      unidadId: unidad,
      cuotaIds: saldoPorCuota(unidad, lista).filter((c) => c.pendiente > 0).map((c) => c.cuota.id),
      monto: r.saldoPendiente,
      fecha: HOY,
      medio: "transferencia",
      referencia,
      origen: "pasarela",
      estado: "aplicado",
      reportadoPor: residentePrincipal(unidad).id,
    };
    if (guardaEnDemo) actualizarDemo((x) => ({ ...x, pagos: [...x.pagos, pago] }));
    router.push(`/residente/mi-cuenta/pago?ref=${referencia}`);
  };

  if (estado === "error")
    return <Banner tone="error" action={<ButtonLink href={`/residente/mi-cuenta?unidad=${unidad}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>No pudimos cargar tu cuenta. Revisa tu conexión e intenta de nuevo.</Banner>;
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={`/residente/mi-cuenta?unidad=${unidad}`} />;
  if (estado === "cargando")
    return (
      <div aria-busy="true" className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card">
        <span className="sr-only">Cargando tu cuenta</span>
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-10 w-48" />
        <Skeleton className="h-11 w-full" />
      </div>
    );

  return (
    <div className="flex flex-col gap-6">
      {offline && <SinConexion />}
      {/* Dirección B: el saldo es la tarjeta destacada de la pantalla, azul noche con Brillo, igual que en Inicio. */}
      <section data-surface="dark" aria-labelledby="t-saldo" className={cx("flex flex-col gap-4 rounded-lg bg-primary p-card text-on-primary", conBrillo)}>
        <Brillo />
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="flex flex-col gap-1">
            <h2 id="t-saldo" className="type-label text-on-primary/80">Saldo pendiente</h2>
            {/* K4: si un pago cambia el saldo, la cifra nueva entra con 4 px de desplazamiento. */}
            <p className="type-display tabular-nums">
              <CifraQueCambia valor={formatCOP(estado === "vacio" ? 0 : r.saldoPendiente)} />
            </p>
          </div>
          {estado !== "vacio" && (
            <span className="[&_.text-text-secondary]:text-on-primary/80">
              <StatusTip value={estadoVisible} align="end" audience="residente" />
            </span>
          )}
        </div>
        {proxima && estado !== "vacio" && (
          <p className="type-body-sm text-on-primary">
            {t("hint", { fee: nombrePeriodo(proxima.cuota.periodo), date: fechaCorta(proxima.cuota.fechaLimite) })}
          </p>
        )}
        {r.saldoPendiente > 0 && !enValidacion && estado !== "vacio" && (
          <ButtonGroup stretch className="tablet:flex-wrap">
            <Button variant="inverse" icon={CreditCard} onClick={pagarEnLinea} disabled={offline} block>
              {t("pay")}
            </Button>
            <Button variant="inverse-quiet" icon={UploadSimple} onClick={() => setSubiendo(true)} disabled={offline} block>
              Subir comprobante
            </Button>
          </ButtonGroup>
        )}
        {r.saldoPendiente === 0 && !enValidacion && estado !== "vacio" && (
          <div className="flex flex-col gap-4 tablet:flex-row tablet:items-center tablet:justify-between">
            <p className="flex items-center gap-2 type-body">
              <CheckCircle size={24} aria-hidden />
              Estás al día
            </p>
            {/* F6: el arrendatario ve y paga la cuota, pero el paz y salvo es del propietario. */}
            {arrendatario ? (
              <p className="type-body-sm text-on-primary/80">El paz y salvo lo pide el propietario.</p>
            ) : (
              <Button variant="inverse" icon={FilePdf} disabled={offline} block>
                Paz y salvo
              </Button>
            )}
          </div>
        )}
      </section>

      {enviado !== null && enValidacion && (
        // K3: comprobante recién enviado, el chulo se dibuja antes del aviso «En validación».
        <p role="status" className="flex items-center gap-2 type-body">
          <Chulo size={24} className="text-secondary" />
          Comprobante enviado.
        </p>
      )}
      {enValidacion && (
        <Banner tone="warning">
          Tu pago de {formatCOP(validando)} está en validación. La administración lo revisa en los próximos días.
          {r.cuotasVencidas >= reglas.cuotasVencidasParaBloqueo && " Mientras tanto, los bloqueos por mora están suspendidos."}
        </Banner>
      )}
      {anulado && (
        <Banner tone="error">
          La administración anuló tu pago de {formatCOP(ANULADO.monto)} del {fechaCorta(ANULADO.fecha)}. Motivo: {ANULADO.motivo}. La cuota vuelve a estar pendiente
          {r.cuotasVencidas >= reglas.cuotasVencidasParaBloqueo ? " y vuelven los bloqueos por mora." : "."}
        </Banner>
      )}
      {rechazado && (
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => setSubiendo(true)}>Subir de nuevo</Button>}>
          La administración rechazó tu comprobante de {formatCOP(rechazado.monto)}. Motivo: {rechazado.motivo}
        </Banner>
      )}
      {r.estado === "en_mora" && !enValidacion && (
        <Banner tone="error">
          <p className="font-semibold">Tienes {r.cuotasVencidas === 1 ? "1 cuota vencida" : `${r.cuotasVencidas} cuotas vencidas`}</p>
          {r.bloqueosActivos ? (
            <p>Mientras te pones al día, no puedes reservar zonas comunes. Tu acceso y el de tu familia no cambian.</p>
          ) : (
            <p>
              Generan interés de mora simple. Si llegas a {reglas.cuotasVencidasParaBloqueo} cuotas vencidas, se bloquean las reservas de zonas comunes; te avisamos {reglas.diasAvisoPrevioBloqueo} días antes.
            </p>
          )}
        </Banner>
      )}
      {favorAplicado > 0 && <Banner tone="info">Tenías {formatCOP(favorAplicado)} a favor y ya se descontaron de la cuota de Diciembre.</Banner>}

      <section className="flex flex-col gap-4">
        <h2 className="type-title-3">Cuotas</h2>
        <DataTable pageSize={20} layout="cards"
          caption="Mis cuotas"
          columns={columns}
          rows={estado === "vacio" ? [] : filas}
          rowKey={(d) => d.cuota.id}
          actions={(d) => (
            <Button size="sm" variant="ghost" onClick={() => setViendo(d)}>
              Ver <span className="sr-only">{nombrePeriodo(d.cuota.periodo)}</span>
            </Button>
          )}
          empty={<EmptyState title="Aún no tienes cuotas" description="Te avisamos cuando la administración envíe el recibo del mes." />}
        />
      </section>

      <DetalleCuota fila={viendo} onClose={() => setViendo(null)} />

      <SubirComprobante
        open={subiendo}
        fallar={estado === "error-accion"}
        unidad={unidad}
        pendientes={filas.filter((d) => d.pendiente > 0)}
        sugerido={r.saldoPendiente}
        onClose={() => setSubiendo(false)}
        onSave={(m, fecha) => {
          setSubiendo(false);
          setEnviado(m);
          // Se aplica a las cuotas pendientes de la más antigua a la más reciente.
          let resto = m;
          const cuotaIds = saldoPorCuota(unidad, lista)
            .filter((d) => d.pendiente > 0)
            .filter((d) => {
              const toca = resto > 0;
              resto -= d.pendiente;
              return toca;
            })
            .map((d) => d.cuota.id);
          const pago: Pago = {
            id: idDemo("pago"),
            unidadId: unidad,
            cuotaIds,
            monto: m,
            fecha,
            medio: "transferencia",
            referencia: `REF-${Date.now().toString().slice(-6)}`,
            origen: "comprobante_residente",
            estado: "en_validacion",
            reportadoPor: residentePrincipal(unidad).id,
          };
          if (guardaEnDemo) actualizarDemo((d) => ({ ...d, pagos: [...d.pagos, pago] }));
        }}
      />
    </div>
  );
}

/** Detalle y recibo de una cuota (C2). */
export function DetalleCuota({ fila, onClose }: { fila: Fila | null; onClose: () => void }) {
  const c = fila?.cuota;
  const partes = c
    ? [
        { label: "Administración", valor: c.valorBase },
        { label: "Parqueadero", valor: c.valorParqueadero },
        { label: "Depósito", valor: c.valorDeposito },
        // Con nombres, una línea por extraordinaria («Extraordinaria: Fachada»); sin ellos, la suma.
        ...(c.extraordinarias?.length ? c.extraordinarias.map((e) => ({ label: `Extraordinaria: ${e.nombre}`, valor: e.valor })) : [{ label: "Extraordinaria", valor: c.valorExtraordinaria }]),
        // Multas firmes: una línea por multa («Multa: Ruido»); sin detalle, la suma.
        ...(c.multas?.length ? c.multas.map((m) => ({ label: `Multa: ${m.falta}`, valor: m.valor })) : [{ label: "Multas", valor: c.valorMultas ?? 0 }]),
        // Canon de zonas comunes: una línea por reserva («Zonas comunes: Salón social»); sin detalle, la suma.
        ...(c.zonasComunes?.length ? c.zonasComunes.map((z) => ({ label: `Zonas comunes: ${z.zona}`, valor: z.valor })) : [{ label: "Zonas comunes", valor: c.valorZonasComunes ?? 0 }]),
        { label: "Interés de mora", valor: c.interesMora },
        { label: "Saldo a favor", valor: -c.saldoAFavorAplicado },
      ].filter((x) => x.valor !== 0)
    : [];
  return (
    <Dialog
      open={fila !== null}
      onOpenChange={(o) => !o && onClose()}
      title={c ? `Cuota de ${nombrePeriodo(c.periodo).toLowerCase()}` : ""}
      description={c ? `Vence el ${fechaCorta(c.fechaLimite)}` : undefined}
      footer={
        <>
          <Button icon={FilePdf}>Descargar recibo</Button>
          <DialogClose asChild>
            <Button variant="ghost">Cerrar</Button>
          </DialogClose>
        </>
      }
    >
      {c && fila && (
        <dl className="grid grid-cols-2 gap-4">
          {partes.map((x) => (
            <Datum key={x.label} label={x.label} numeric>
              {formatCOP(x.valor)}
            </Datum>
          ))}
          <Datum label="Total" numeric strong>
            {formatCOP(c.total)}
          </Datum>
          <Datum label="Pendiente" numeric strong>
            {formatCOP(fila.pendiente)}
          </Datum>
        </dl>
      )}
    </Dialog>
  );
}

export function SubirComprobante({
  open,
  fallar,
  unidad,
  pendientes,
  sugerido,
  hoy = HOY,
  onClose,
  onSave,
}: {
  open: boolean;
  /** E1 (demo): el envío falla la primera vez; el diálogo no se cierra y los datos se conservan. */
  fallar?: boolean;
  unidad: string;
  pendientes: Fila[];
  sugerido: number;
  /** Fecha del pago por defecto (yyyy-mm-dd); la demo usa su día fijo. */
  hoy?: string;
  onClose: () => void;
  /** Con API devuelve una promesa: false deja el diálogo abierto con los datos y el botón en «Reintentar» (E1). */
  onSave: (monto: number, fecha: string, extra: { cuota: string; archivo: File }) => void | Promise<boolean>;
}) {
  const [archivo, setArchivo] = useState<File | null>(null);
  const [err, setErr] = useState<Record<string, string | undefined>>({});
  const [fallo, setFallo] = useState(false);
  const [enviando, setEnviando] = useState(false);
  return (
    <Dialog
      footer={
        <>
        <Button type="submit" form="form-comprobante" loading={enviando}>{fallo ? "Reintentar" : "Enviar comprobante"}</Button>
        <DialogClose asChild>
          <Button variant="ghost">Cancelar</Button>
        </DialogClose>
        </>
      } open={open} onOpenChange={(o) => !o && (setErr({}), onClose())} title="Subir comprobante" description={`Unidad ${unidad}. La administración lo compara con lo recibido en la cuenta.`}>
      <form
          id="form-comprobante"
        noValidate
        className="flex flex-col gap-6"
        onSubmit={(e) => {
          e.preventDefault();
          const d = new FormData(e.currentTarget);
          const monto = Number(String(d.get("monto")).replace(/\D/g, ""));
          const next = { archivo: archivo ? undefined : "Elige la foto o el PDF del comprobante", monto: monto > 0 ? undefined : "Escribe el monto que pagaste", fecha: d.get("fecha") ? undefined : "Elige la fecha del pago" };
          setErr(next);
          const primero = next.archivo ? "input[type=file]" : next.monto ? '[name="monto"]' : next.fecha ? '[name="fecha"]' : null;
          if (primero) {
            (e.currentTarget.querySelector(primero) as HTMLElement | null)?.focus();
            return;
          }
          if (fallar && !fallo) return setFallo(true);
          const r = onSave(monto, String(d.get("fecha")) || hoy, { cuota: String(d.get("cuota") ?? ""), archivo: archivo! });
          if (r instanceof Promise) {
            setEnviando(true);
            r.then((ok) => {
              setEnviando(false);
              setFallo(!ok);
            });
          }
        }}
      >
        {fallo && <ErrorAccion que="enviar el comprobante" />}
        <FileField label="Comprobante" name="comprobante" accept="image/*,application/pdf" onFile={setArchivo} error={err.archivo} required />
        <Field label="Monto pagado" name="monto" inputMode="numeric" defaultValue={String(sugerido)} help="En pesos, sin puntos" error={err.monto} required />
        <Field label="Fecha del pago" name="fecha" type="date" defaultValue={hoy} error={err.fecha} required />
        <Select label="Cuota que pagas" name="cuota" defaultValue={pendientes[0]?.cuota.id}>
          {pendientes.map((d) => (
            <option key={d.cuota.id} value={d.cuota.id}>
              {nombrePeriodo(d.cuota.periodo)}, {formatCOP(d.pendiente)}
            </option>
          ))}
          <option value="varias">Varias cuotas</option>
        </Select>
      </form>
    </Dialog>
  );
}
