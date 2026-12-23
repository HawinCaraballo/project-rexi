"use client";

import { useState, type ReactNode } from "react";
import { FilePdf, Plus, Receipt } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { Combobox } from "@/components/ui/Combobox";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { CifraQueCambia } from "@/components/ui/Movimiento";
import { StatusTip } from "@/components/ui/StatusTip";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import type { MedioPago } from "@/data";
import { formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { cuotaDeApi, DetalleCuota, type CuotaConSaldo } from "@/modules/finance/components/DetalleCuota";
import { InteresDeMora } from "@/modules/finance/components/InteresDeMora";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId, useComplex } from "@/modules/residential/hooks/useResidential";
import { unitAccountService } from "@/modules/finance/services/feeService";
import { textoBloqueosAdmin } from "@/modules/finance/mora";
import { unitLabel } from "@/modules/residential/types";
import { useAccountUnits, useRegisterPayment, useUnitAccount, useVoidPayment } from "@/modules/finance/hooks/useFees";
import type { AccountFee, AccountStatus, PaymentMethod, PaymentRow, PaymentStatus } from "@/modules/finance/types";
import type { ApiError } from "@/types/api";
import { AnularPago, ReciboDialog, RegistrarPago } from "./EstadoDeCuenta";

const estadoPago: Record<PaymentStatus, string> = { applied: "Aplicado", inValidation: "En validación", rejected: "Rechazado", voided: "Anulado" };
const medio: Record<PaymentMethod, string> = { transfer: "Transferencia", consignment: "Consignación", cash: "Efectivo" };
/** El pago en línea no lo registra nadie a mano: el medio sale de su origen. */
const medioDe = (p: PaymentRow) => (p.origin === "gateway" ? "Pago en línea" : p.method ? medio[p.method] : "");
const aMetodo: Record<MedioPago, PaymentMethod> = { transferencia: "transfer", consignacion: "consignment", efectivo: "cash" };
const aEstado: Record<AccountStatus, "pagado" | "pendiente" | "en-mora" | "en-validacion"> = {
  paid: "pagado",
  pending: "pendiente",
  overdue: "en-mora",
  inValidation: "en-validacion",
};

const colCuotas: Column<AccountFee>[] = [
  { key: "periodo", header: "Cuota", mobile: "title", render: (f) => nombrePeriodo(f.period) },
  { key: "limite", header: "Fecha límite", render: (f) => fechaCorta(f.dueDate) },
  { key: "total", header: "Valor", numeric: true, emphasis: true, render: (f) => formatCOP(f.total) },
  {
    key: "pendiente",
    header: "Pendiente",
    numeric: true,
    render: (f) => (f.overdue ? <span className="font-medium text-danger">{formatCOP(f.pending)} vencido</span> : formatCOP(f.pending)),
  },
];

const colPagos: Column<PaymentRow>[] = [
  { key: "fecha", header: "Fecha", mobile: "title", render: (p) => fechaCorta(p.paidOn) },
  { key: "estado", header: "Estado", mobile: "status", render: (p) => estadoPago[p.status] },
  // Dato pendiente: el comprobante del residente aún no pide el medio.
  { key: "medio", header: "Medio", render: medioDe },
  { key: "ref", header: "Referencia", render: (p) => p.reference || "Sin referencia" },
  { key: "monto", header: "Monto", numeric: true, emphasis: true, render: (p) => <span className={p.status === "voided" ? "line-through" : undefined}>{formatCOP(p.amount)}</span> },
  // El motivo va en su propia columna: cada celda queda de una línea y todas las filas del mismo alto.
  { key: "detalle", header: "Detalle", wide: true, render: (p) => p.voidReason ?? p.rejectionReason ?? "" },
];

/** A5 Estado de cuenta contra la API (CU-1.02.09): saldo, cuotas y pagos de una unidad, y registrar un pago directo. */
/** `unidadInicial`: id de la unidad, cuando se llega desde la ficha del residente. */
export function EstadoDeCuentaApi({ unidadInicial }: { unidadInicial?: string }) {
  const listo = useRequireSession();
  const activo = useActiveComplexId();
  const complexId = listo ? activo.id : null;
  const unidades = useAccountUnits(complexId);
  const [elegida, setElegida] = useState<string | null>(unidadInicial ?? null);
  const unitId = elegida ?? unidades.data?.[0]?.unitId ?? null;
  const q = useUnitAccount(complexId, unitId);
  const registrar = useRegisterPayment(complexId, unitId);
  const [abierto, setAbierto] = useState(false);
  const anular = useVoidPayment(complexId, unitId);
  const [anulando, setAnulando] = useState<PaymentRow | null>(null);
  const [resultado, setResultado] = useState<string | null>(null);
  const conjunto = useComplex(complexId);
  const [viendo, setViendo] = useState<CuotaConSaldo | null>(null);
  const [recibo, setRecibo] = useState<PaymentRow | null>(null);
  const [errorRecibo, setErrorRecibo] = useState<string | null>(null);
  const [errorPaz, setErrorPaz] = useState(false);
  const [bajandoPaz, setBajandoPaz] = useState(false);

  const c = q.data?.account;
  const etiqueta = c ? unitLabel(c) : "";
  const titulo = (aside?: ReactNode) => (
    <PageTitle title="Estado de cuenta" description="Registra pagos recibidos directamente, anula los registrados por error y descarga el paz y salvo." aside={aside} />
  );

  if (unidades.isError || q.isError) {
    return (
      <>
        {titulo()}
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => (unidades.isError ? unidades.refetch() : q.refetch())}>Reintentar</Button>}>
          No se pudo cargar el estado de cuenta. Revisa la conexión e intenta de nuevo.
        </Banner>
      </>
    );
  }

  const cargando = !c;
  return (
    <>
      {titulo(
        <ButtonGroup align="end">
          <Button icon={Plus} onClick={() => setAbierto(true)} disabled={cargando} block>
            Registrar pago
          </Button>
          {c && c.balanceDue === 0 && c.fees.length > 0 && (
            <Button
              variant="secondary"
              icon={FilePdf}
              loading={bajandoPaz}
              block
              onClick={() => {
                setBajandoPaz(true);
                setErrorPaz(false);
                unitAccountService
                  .clearance(complexId!, unitId!, etiqueta)
                  .catch(() => setErrorPaz(true))
                  .finally(() => setBajandoPaz(false));
              }}
            >
              Paz y salvo
            </Button>
          )}
        </ButtonGroup>,
      )}
      <div className="flex flex-col gap-8">
        <Combobox
          label="Unidad"
          className="tablet:w-80"
          value={unitId}
          onChange={(v) => {
            setElegida(v);
            setResultado(null);
            setErrorPaz(false);
          }}
          options={(unidades.data ?? []).map((u) => ({ value: u.unitId, label: unitLabel(u), hint: u.ownerName ?? "Sin nombre" }))}
        />

        {cargando ? (
          <Panel>
            <div aria-busy="true" className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
              <span className="sr-only">Cargando el estado de cuenta</span>
              {[0, 1, 2, 3].map((i) => (
                <Skeleton key={i} className="h-12 w-32" />
              ))}
            </div>
          </Panel>
        ) : (
          <Panel>
            <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
              <Datum label="Saldo pendiente" strong numeric>
                <CifraQueCambia valor={formatCOP(c.balanceDue)} />
              </Datum>
              <div className="flex flex-col gap-1">
                <dt className="type-caption text-text-tertiary">Estado</dt>
                <dd>
                  <StatusTip value={aEstado[c.status]} />
                </dd>
              </div>
              <Datum label="Saldo a favor" numeric>{formatCOP(c.creditBalance)}</Datum>
              <Datum label="Propietario">{q.data?.ownerName ?? "Sin nombre"}</Datum>
            </dl>
          </Panel>
        )}

        {resultado && <Banner tone="info" live>{resultado}</Banner>}
        {errorPaz && <Banner tone="error" live>No se pudo descargar el paz y salvo. Revisa la conexión e intenta de nuevo.</Banner>}
        {/* CU-1.09.06: los bloqueos por mora que aplican hoy y los suspendidos por un comprobante en validación. */}
        {c?.arrears && c.arrears.blocked.length > 0 && <Banner tone="warning">{textoBloqueosAdmin(c.arrears.blocked)}</Banner>}
        {c?.arrears && c.arrears.suspended.length > 0 && (
          <Banner tone="warning">Hay un comprobante en validación. Los bloqueos por mora están suspendidos hasta que lo valides o lo rechaces.</Banner>
        )}

        <section className="flex flex-col gap-4">
          <h2 className="type-title-3">Cuotas</h2>
          <DataTable
            pageSize={20}
            caption={`Cuotas de ${etiqueta}`}
            columns={colCuotas}
            rows={c?.fees ?? []}
            loading={cargando}
            rowKey={(f) => f.id}
            actions={(f) => (
              <Button size="sm" variant="ghost" onClick={() => setViendo(cuotaDeApi(f))}>
                Ver <span className="sr-only">{nombrePeriodo(f.period)}</span>
              </Button>
            )}
            empty={<EmptyState title="Esta unidad aún no tiene cuotas" description="Aparecen cuando se generen las del próximo mes." />}
          />
        </section>

        {c && <InteresDeMora account={c} />}

        <section className="flex flex-col gap-4">
          <h2 className="type-title-3">Pagos</h2>
          <DataTable
            pageSize={20}
            caption={`Pagos de ${etiqueta}`}
            columns={colPagos}
            rows={q.data?.payments ?? []}
            loading={cargando}
            rowKey={(p) => p.id}
            actions={(p) =>
              p.status === "applied" ? (
                <>
                  {p.receiptCode && (
                    <Button
                      size="sm"
                      variant="ghost"
                      icon={Receipt}
                      onClick={() => {
                        setErrorRecibo(null);
                        setRecibo(p);
                      }}
                    >
                      Recibo <span className="sr-only">del pago del {fechaCorta(p.paidOn)}</span>
                    </Button>
                  )}
                  <Button size="sm" variant="ghost" onClick={() => setAnulando(p)}>
                    Anular <span className="sr-only">pago del {fechaCorta(p.paidOn)}</span>
                  </Button>
                </>
              ) : null
            }
            empty={<EmptyState title="Sin pagos registrados" />}
          />
        </section>

        <DetalleCuota fila={viendo} onClose={() => setViendo(null)} />

        <ReciboDialog
          numero={recibo?.receiptCode ?? null}
          conjunto={conjunto.data?.name ?? ""}
          datos={
            recibo && {
              unidad: etiqueta,
              propietario: q.data?.ownerName ?? "Sin nombre",
              fecha: recibo.paidOn,
              medio: medioDe(recibo),
              referencia: recibo.reference || "Sin referencia",
              aplicadoA: recibo.periods,
              monto: recibo.amount,
              multas: recibo.fineItems?.map((m) => ({ falta: m.offense, valor: m.amount })),
            }
          }
          error={errorRecibo}
          onClose={() => setRecibo(null)}
          onDescargar={() =>
            unitAccountService.receipt(complexId!, unitId!, recibo!.id, recibo!.receiptCode!).catch(() => setErrorRecibo("No se pudo descargar el recibo. Revisa la conexión e intenta de nuevo."))
          }
          onReenviar={() =>
            unitAccountService
              .resendReceipt(complexId!, unitId!, recibo!.id)
              .then(() => {
                // Dato pendiente: el envío real; hoy la API lo registra.
                setRecibo(null);
                setResultado(`Recibo ${recibo!.receiptCode} reenviado al residente.`);
              })
              .catch(() => setErrorRecibo("No se pudo reenviar el recibo. Revisa la conexión e intenta de nuevo."))
          }
        />

        <AnularPago
          key={anulando?.id ?? "cerrado"}
          pago={anulando ? { monto: anulando.amount, fecha: anulando.paidOn } : null}
          unidad={etiqueta}
          devuelveMora={anulando?.voidReturnsArrears ?? false}
          onClose={() => setAnulando(null)}
          onSave={(motivo) => {
            const p = anulando!;
            return anular
              .mutateAsync({ paymentId: p.id, reason: motivo })
              .then((r) => {
                setAnulando(null);
                // Dato pendiente: el aviso al residente solo se registra en el log.
                setResultado(
                  r.returnedToArrears
                    ? `Pago del ${fechaCorta(p.paidOn)} anulado. ${etiqueta} volvió a quedar en mora: Los bloqueos por mora volvieron y le avisamos al residente.`
                    : `Pago del ${fechaCorta(p.paidOn)} anulado. El saldo se recalculó y el pago queda en el historial.`,
                );
                return true;
              })
              .catch(() => false);
          }}
        />

        <RegistrarPago
          key={`${unitId}-${String(abierto)}`}
          open={abierto}
          unidad={etiqueta}
          hoy={new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" })}
          onClose={() => setAbierto(false)}
          onSave={(p) =>
            registrar
              .mutateAsync({ amount: p.monto, paidOn: p.fecha, method: aMetodo[p.medio], reference: p.referencia === "Sin referencia" ? undefined : p.referencia })
              .then((r) => {
                setAbierto(false);
                // Dato pendiente: el recibo al residente aún no se envía; el texto es el del prototipo.
                setResultado(
                  r.outcome === "exact"
                    ? `Pago de ${formatCOP(r.amount)} registrado. ${etiqueta} quedó al día y se quitaron los bloqueos por mora. Recibo enviado al residente.`
                    : `Pago de ${formatCOP(r.amount)} registrado. Quedó un saldo a favor de ${formatCOP(r.creditBalance)} para la próxima cuota. Recibo enviado al residente.`,
                );
                return true as boolean | string;
              })
              // El abono parcial (409) sigue bloqueado: se muestra el motivo de la API. Otro error deja «No se pudo registrar el pago».
              .catch((e: ApiError) => (e?.status === 409 ? e.title : false))
          }
        />
      </div>
    </>
  );
}
