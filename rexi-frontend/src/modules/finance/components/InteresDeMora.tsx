"use client";

import { useTranslations } from "next-intl";
import { formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import type { Account, LateInterestLine } from "../types";

/** Cómo se calculó el interés de mora (openspec/changes/interes-de-mora): el que corre hoy y el ya cobrado en cada cuota. */
export function InteresDeMora({ account }: { account: Account }) {
  const t = useTranslations("interesMora");
  const corre = account.pendingLateInterest;
  const cobradas = account.fees.filter((f) => f.lateInterestItems?.length);
  if (!corre && cobradas.length === 0) return null;

  const linea = (l: LateInterestLine) => (
    <li key={`${l.sourceFeeId}-${l.from}`} className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1">
      <span className="type-body-sm text-text-secondary">
        {t(l.kind === "fixedPerDay" ? "account.lineFixed" : "account.linePercent", {
          fee: nombrePeriodo(l.period),
          base: formatCOP(l.base),
          days: l.days,
          value: l.kind === "fixedPerDay" ? formatCOP(l.value) : l.value,
        })}
      </span>
      <span className="type-body font-semibold tabular-nums">{formatCOP(l.amount)}</span>
    </li>
  );

  return (
    <section className="flex flex-col gap-4">
      <h2 className="type-title-3">{t("account.title")}</h2>
      <div className="flex flex-col gap-6 rounded-lg bg-surface p-card shadow-card">
        {corre && (
          <div className="flex flex-col gap-2">
            <p className="type-label">{t("account.running", { amount: formatCOP(corre.amount), date: fechaCorta(corre.cutOff) })}</p>
            <ul className="flex flex-col gap-2">{corre.lines.map(linea)}</ul>
            <p className="type-body-sm text-text-secondary">{t("account.next")}</p>
          </div>
        )}
        {cobradas.map((f) => (
          <div key={f.id} className="flex flex-col gap-2">
            <p className="type-label">{t("account.charged", { fee: nombrePeriodo(f.period), amount: formatCOP(f.lateInterest) })}</p>
            <ul className="flex flex-col gap-2">{f.lateInterestItems!.map(linea)}</ul>
          </div>
        ))}
      </div>
    </section>
  );
}
