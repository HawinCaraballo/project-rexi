"use client";

import { useTranslations } from "next-intl";
import { AHORA, pagos as pagosEjemplo, resumenCuenta } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Skeleton } from "@/components/ui/DataTable";
import { NoExiste } from "@/components/ui/Estados";
import { isApiError } from "@/lib/apiErrors";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useDemo } from "@/lib/demo/store";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { ResultadoPago } from "@/modules/finance/components/ResultadoPago";
import { useOnlinePayment } from "@/modules/finance/hooks/useFees";
import type { OnlinePaymentStatus } from "@/modules/finance/types";

const path = "/residente/mi-cuenta/pago";

/** Retorno de la pasarela: aprobado, rechazado o pendiente. */
export function Pago({ referencia, estado }: { referencia: string; estado: string }) {
  return USE_DEMO_DATA ? <PagoDemo referencia={referencia} estado={estado} /> : <PagoApi referencia={referencia} />;
}

function PagoApi({ referencia }: { referencia: string }) {
  const listo = useRequireSession();
  const q = useOnlinePayment(listo && referencia ? referencia : null);
  if (!referencia || (isApiError(q.error) && q.error.status === 404)) return <NoEncontrado />;
  if (q.data) return <ResultadoPago pago={q.data} />;
  return q.isError ? <ErrorDeCarga onRetry={() => void q.refetch()} /> : <Cargando />;
}

const estados: Record<string, OnlinePaymentStatus> = { normal: "approved", rechazado: "failed", pendiente: "pending" };

function PagoDemo({ referencia, estado }: { referencia: string; estado: string }) {
  const { pagos } = useDemo();
  const hecho = pagos.find((p) => p.referencia === referencia && p.origen === "pasarela");
  if (estado === "cargando") return <Cargando />;
  if (estado === "error") return <ErrorDeCarga />;
  if (estado === "no-existe") return <NoEncontrado />;
  const status = estados[estado] ?? "approved";
  return (
    <ResultadoPago
      pago={{
        reference: hecho?.referencia ?? "RX-4F1C9A27E0B35D68A1C2",
        amount: hecho?.monto ?? resumenCuenta("A-103", AHORA, pagosEjemplo).saldoPendiente,
        status,
        checkoutUrl: null,
        receiptCode: status === "approved" ? "RC-0148" : null,
      }}
    />
  );
}

function Cargando() {
  const t = useTranslations("pagoEnLinea");
  return (
    <div aria-busy="true" className="flex flex-col gap-4 rounded-lg bg-surface p-card shadow-card">
      <span className="sr-only">{t("loading")}</span>
      <Skeleton className="h-8 w-48" />
      <Skeleton className="h-4 w-full" />
      <Skeleton className="h-4 w-32" />
    </div>
  );
}

function ErrorDeCarga({ onRetry }: { onRetry?: () => void }) {
  const t = useTranslations("pagoEnLinea");
  return (
    <Banner
      tone="error"
      action={
        onRetry ? (
          <Button size="sm" variant="secondary" onClick={onRetry}>{t("retry")}</Button>
        ) : (
          <ButtonLink href={path} size="sm" variant="secondary">{t("retry")}</ButtonLink>
        )
      }
    >
      {t("loadError")}
    </Banner>
  );
}

function NoEncontrado() {
  const t = useTranslations("pagoEnLinea");
  return <NoExiste titulo={t("notFoundTitle")} descripcion={t("notFoundDescription")} volver="/residente/mi-cuenta" etiqueta={t("backToAccount")} />;
}
