"use client";

import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Estado, type Tono } from "@/components/ui/Estado";
import { Chulo } from "@/components/ui/Movimiento";
import { formatCOP } from "@/lib/format";
import type { OnlinePayment, OnlinePaymentStatus } from "../types";

const tono: Record<OnlinePaymentStatus, Tono> = { approved: "bien", failed: "problema", pending: "espera" };

/** Cómo quedó un pago en línea (openspec/changes/pago-en-linea-pse). *Supuesto*: pantalla y textos nuevos, sin fuente en el prototipo. */
export function ResultadoPago({ pago }: { pago: OnlinePayment }) {
  const t = useTranslations("pagoEnLinea");
  const { status } = pago;
  return (
    <div className="flex flex-col gap-6">
      <section aria-labelledby="t-resultado" className="flex flex-col gap-4 rounded-lg bg-surface p-card shadow-card">
        {/* `role="status"`: si estaba pendiente y se confirma con la pantalla abierta, el lector lo anuncia. */}
        <div role="status" className="flex flex-col items-start gap-2">
          {status === "approved" && <Chulo className="text-secondary" />}
          <h2 id="t-resultado" className="type-title-2">{t(`${status}.title`)}</h2>
          <p className="max-w-reading type-body text-text-secondary">{t(`${status}.description`)}</p>
        </div>
        <dl className="grid gap-4 tablet:grid-cols-2">
          <Dato label={t("state")}>
            <Estado tono={tono[status]}>{t(`${status}.state`)}</Estado>
          </Dato>
          <Dato label={t("amount")}>
            <span className="tabular-nums">{formatCOP(pago.amount)}</span>
          </Dato>
          <Dato label={t("reference")}>
            <span className="break-all">{pago.reference}</span>
          </Dato>
          {pago.receiptCode && <Dato label={t("receipt")}>{pago.receiptCode}</Dato>}
        </dl>
      </section>
      {status === "pending" && <Banner tone="warning">{t("pending.notice")}</Banner>}
      <ButtonGroup stretch>
        <ButtonLink href="/residente/mi-cuenta">{t(status === "failed" ? "retryPayment" : "backToAccount")}</ButtonLink>
      </ButtonGroup>
    </div>
  );
}

function Dato({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="flex flex-col items-start gap-1">
      <dt className="type-caption text-text-tertiary">{label}</dt>
      <dd className="type-body">{children}</dd>
    </div>
  );
}
