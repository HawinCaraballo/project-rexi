"use client";

import { useMemo, useState } from "react";
import { useLocale, useTranslations } from "next-intl";
import { CheckCircle, CreditCard, FilePdf, UploadSimple } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { StatusTip } from "@/components/ui/StatusTip";
import { Brillo, conBrillo } from "@/components/ui/Brillo";
import { isApiError } from "@/lib/apiErrors";
import { cx, formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyAccount, useStartOnlinePayment, useSubmitReceipt } from "@/modules/finance/hooks/useFees";
import { accountService } from "@/modules/finance/services/feeService";
import { cuotasVencidas, textoMora } from "@/modules/finance/mora";
import type { AccountFee, AccountStatus } from "@/modules/finance/types";
import { cuotaDeApi, DetalleCuota, type CuotaConSaldo } from "@/modules/finance/components/DetalleCuota";
import { InteresDeMora } from "@/modules/finance/components/InteresDeMora";
import { unitLabel } from "@/modules/residential/types";
import { Chulo } from "@/components/ui/Movimiento";
import { SubirComprobante } from "./MiCuenta";

/** Estado de la cuenta → estado del StatusTip (mismos textos de ayuda que la demo). */
const aEstado: Record<AccountStatus, "pagado" | "pendiente" | "en-mora" | "en-validacion"> = { paid: "pagado", pending: "pendiente", overdue: "en-mora", inValidation: "en-validacion" };

const columns: Column<AccountFee>[] = [
  { key: "periodo", header: "Cuota", mobile: "title", render: (f) => nombrePeriodo(f.period) },
  { key: "estado", header: "Estado", mobile: "status", render: (f) => (f.pending === 0 ? "Pagada" : f.overdue ? "Vencida" : "Por pagar") },
  { key: "limite", header: "Fecha límite", render: (f) => fechaCorta(f.dueDate) },
  { key: "valor", header: "Valor", numeric: true, emphasis: true, render: (f) => formatCOP(f.total) },
  // Pagada: no se repite «$ 0»; el estado ya lo dice.
  { key: "pendiente", header: "Pendiente", numeric: true, emphasis: true, render: (f) => (f.pending === 0 ? "" : formatCOP(f.pending)) },
];

/** C2 Mi cuenta contra la API (CU-1.02.06): saldo, estado y cuotas enviadas de la unidad del residente. */
export function MiCuentaApi() {
  const listo = useRequireSession();
  const q = useMyAccount(listo);
  const [viendo, setViendo] = useState<CuotaConSaldo | null>(null);
  const [subiendo, setSubiendo] = useState(false);
  const [enviado, setEnviado] = useState(false);
  const [bajandoPaz, setBajandoPaz] = useState(false);
  const [errorPaz, setErrorPaz] = useState(false);
  const [bajandoRecibo, setBajandoRecibo] = useState(false);
  const [errorRecibo, setErrorRecibo] = useState(false);
  const subir = useSubmitReceipt();
  const t = useTranslations("pagoEnLinea");
  const idioma = useLocale();
  const pagar = useStartOnlinePayment();
  // El botón sigue cargando mientras el navegador abre la página del proveedor.
  const [saliendo, setSaliendo] = useState(false);
  const c = q.data;
  // La API devuelve de la más reciente a la más antigua; la próxima a pagar es la pendiente más antigua.
  const proxima = useMemo(() => c?.fees.filter((f) => f.pending > 0).at(-1), [c]);
  const favor = c?.fees[0]?.creditApplied ?? 0;

  if (q.isError) {
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => q.refetch()}>Reintentar</Button>}>
        No pudimos cargar tu cuenta. Revisa tu conexión e intenta de nuevo.
      </Banner>
    );
  }
  if (!c) {
    return (
      <div aria-busy="true" className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card">
        <span className="sr-only">Cargando tu cuenta</span>
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-10 w-48" />
        <Skeleton className="h-11 w-full" />
      </div>
    );
  }

  const vacia = c.fees.length === 0;
  return (
    <div className="flex flex-col gap-6">
      <p className="type-body text-text-secondary">Unidad {unitLabel(c)}</p>
      {/* El saldo es la tarjeta destacada de la pantalla, azul noche con Brillo, igual que en la demo. */}
      <section data-surface="dark" aria-labelledby="t-saldo" className={cx("flex flex-col gap-4 rounded-lg bg-primary p-card text-on-primary", conBrillo)}>
        <Brillo />
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="flex flex-col gap-1">
            <h2 id="t-saldo" className="type-label text-on-primary/80">Saldo pendiente</h2>
            <p className="type-display tabular-nums">{formatCOP(c.balanceDue)}</p>
          </div>
          {!vacia && (
            <span className="[&_.text-text-secondary]:text-on-primary/80">
              <StatusTip value={aEstado[c.status]} align="end" audience="residente" />
            </span>
          )}
        </div>
        {proxima && (
          <p className="type-body-sm text-on-primary">
            {c.onlinePayment ? (
              t("hint", { fee: nombrePeriodo(proxima.period), date: fechaCorta(proxima.dueDate) })
            ) : (
              <>
                {nombrePeriodo(proxima.period)} vence el {fechaCorta(proxima.dueDate)}. Paga por consignación o transferencia a la cuenta del conjunto y sube el comprobante.
              </>
            )}
          </p>
        )}
        {c.balanceDue > 0 && c.status !== "inValidation" && (
          <ButtonGroup stretch className="tablet:flex-wrap">
            {c.onlinePayment && (
              <Button
                variant="inverse"
                icon={CreditCard}
                loading={pagar.isPending || saliendo}
                loadingLabel={t("paying")}
                block
                onClick={() =>
                  pagar.mutate(idioma, {
                    onSuccess: (p) => {
                      if (!p.checkoutUrl) return;
                      setSaliendo(true);
                      window.location.assign(p.checkoutUrl);
                    },
                  })
                }
              >
                {t("pay")}
              </Button>
            )}
            <Button variant={c.onlinePayment ? "inverse-quiet" : "inverse"} icon={UploadSimple} onClick={() => setSubiendo(true)} block>
              Subir comprobante
            </Button>
          </ButtonGroup>
        )}
        {c.balanceDue === 0 && !vacia && (
          <div className="flex flex-col gap-4 tablet:flex-row tablet:items-center tablet:justify-between">
            <p className="flex items-center gap-2 type-body">
              <CheckCircle size={24} aria-hidden />
              Estás al día
            </p>
            {/* F6: el arrendatario ve y paga la cuota, pero el paz y salvo es del propietario. */}
            {c.relation === "tenant" ? (
              <p className="type-body-sm text-on-primary/80">El paz y salvo lo pide el propietario.</p>
            ) : (
              <Button
                variant="inverse"
                icon={FilePdf}
                loading={bajandoPaz}
                block
                onClick={() => {
                  setBajandoPaz(true);
                  setErrorPaz(false);
                  accountService
                    .clearance()
                    .catch(() => setErrorPaz(true))
                    .finally(() => setBajandoPaz(false));
                }}
              >
                Paz y salvo
              </Button>
            )}
          </div>
        )}
      </section>
      {pagar.isError &&
        (isApiError(pagar.error) && pagar.error.status === 409 ? <Banner tone="info" live>{t("upToDate")}</Banner> : <Banner tone="error">{t("startError")}</Banner>)}
      {errorPaz && <Banner tone="error" live>No pudimos descargar tu paz y salvo. Revisa tu conexión e intenta de nuevo.</Banner>}

      {enviado && c.status === "inValidation" && (
        // K3: comprobante recién enviado, el chulo se dibuja antes del aviso «En validación».
        <p role="status" className="flex items-center gap-2 type-body">
          <Chulo size={24} className="text-secondary" />
          Comprobante enviado.
        </p>
      )}
      {c.status === "inValidation" && (
        <Banner tone="warning">
          Tu pago de {formatCOP(c.validatingAmount)} está en validación. La administración lo revisa en los próximos días.
          {(c.arrears?.suspended.length ?? 0) > 0 && " Mientras tanto, los bloqueos por mora están suspendidos."}
        </Banner>
      )}
      {c.lastVoided && (
        <Banner tone="error">
          La administración anuló tu pago de {formatCOP(c.lastVoided.amount)} del {fechaCorta(c.lastVoided.paidOn)}. Motivo: {c.lastVoided.reason}. La cuota vuelve a estar pendiente
          {(c.arrears?.blocked.length ?? 0) > 0 ? " y vuelven los bloqueos por mora." : "."}
        </Banner>
      )}
      {c.lastRejected && c.status !== "inValidation" && (
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => setSubiendo(true)}>Subir de nuevo</Button>}>
          La administración rechazó tu comprobante de {formatCOP(c.lastRejected.amount)}. Motivo: {c.lastRejected.reason}
        </Banner>
      )}
      {c.status === "overdue" && (
        <Banner tone="error">
          <p className="font-semibold">Tienes {cuotasVencidas(c.overdueCount)}</p>
          <p>{textoMora(c.arrears, Boolean(c.pendingLateInterest))}</p>
        </Banner>
      )}
      {favor > 0 && c.fees[0] && (
        <Banner tone="info">
          Tenías {formatCOP(favor)} a favor y ya se descontaron de la cuota de {nombrePeriodo(c.fees[0].period).split(" ")[0]}.
        </Banner>
      )}

      <section className="flex flex-col gap-4">
        <h2 className="type-title-3">Cuotas</h2>
        <DataTable
          pageSize={20}
          layout="cards"
          caption="Mis cuotas"
          columns={columns}
          rows={c.fees}
          rowKey={(f) => f.id}
          actions={(f) => (
            <Button size="sm" variant="ghost" onClick={() => setViendo(cuotaDeApi(f))}>
              Ver <span className="sr-only">{nombrePeriodo(f.period)}</span>
            </Button>
          )}
          empty={<EmptyState title="Aún no tienes cuotas" description="Te avisamos cuando la administración envíe el recibo del mes." />}
        />
      </section>

      <InteresDeMora account={c} />

      <DetalleCuota
        fila={viendo}
        error={errorRecibo ? "No pudimos descargar tu recibo. Revisa tu conexión e intenta de nuevo." : null}
        accion={
          <Button
            icon={FilePdf}
            loading={bajandoRecibo}
            onClick={() => {
              if (!viendo) return;
              setBajandoRecibo(true);
              setErrorRecibo(false);
              accountService
                .feeReceipt(viendo.cuota.id, viendo.cuota.periodo)
                .catch(() => setErrorRecibo(true))
                .finally(() => setBajandoRecibo(false));
            }}
          >
            Descargar recibo
          </Button>
        }
        onClose={() => {
          setViendo(null);
          setErrorRecibo(false);
        }}
      />

      <SubirComprobante
        key={String(subiendo)}
        open={subiendo}
        unidad={unitLabel(c)}
        pendientes={[...c.fees].reverse().filter((f) => f.pending > 0).map(cuotaDeApi)}
        sugerido={c.balanceDue}
        hoy={new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" })}
        onClose={() => setSubiendo(false)}
        onSave={(amount, paidOn, { cuota, archivo }) =>
          subir
            .mutateAsync({ file: archivo, amount, paidOn, feeId: cuota === "varias" ? undefined : cuota })
            .then(() => {
              setSubiendo(false);
              setEnviado(true);
              return true;
            })
            // E1: el diálogo sigue abierto con los datos y el botón dice «Reintentar».
            .catch(() => false)
        }
      />
    </div>
  );
}
