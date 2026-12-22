"use client";

import { useState, type FormEvent } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/DataTable";
import { Field, MoneyField, Select } from "@/components/ui/Field";
import { Segmented } from "@/components/ui/Segmented";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaConAnio } from "@/lib/fechas";
import { formatCOP } from "@/lib/format";
import { Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useLateInterest, useSaveLateInterest } from "@/modules/finance/hooks/useLateInterest";
import type { LateInterest, LateInterestKind } from "@/modules/finance/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";

const DIAS = [1, 3, 5, 8, 10, 15];
/** Ejemplo del cálculo: una cuota de $ 400.000 con 15 días de mora. */
const EJEMPLO = { saldo: 400_000, dias: 15 };

export function ConfigurarInteres() {
  useRequireSession();
  const t = useTranslations("interesMora");
  const { id: complexId } = useActiveComplexId();
  const q = useLateInterest(complexId);

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );
  if (!q.data)
    return (
      <div aria-busy="true">
        <span className="sr-only">{t("loading")}</span>
        <Skeleton className="h-40 w-full rounded-lg" />
      </div>
    );
  return <Formulario key={complexId} complexId={complexId} actual={q.data} />;
}

function Formulario({ complexId, actual }: { complexId: string | null; actual: LateInterest }) {
  const t = useTranslations("interesMora");
  const guardar = useSaveLateInterest(complexId);
  const [kind, setKind] = useState<LateInterestKind>(actual.kind);
  const [porcentaje, setPorcentaje] = useState(actual.kind === "monthlyPercent" ? String(actual.value).replace(".", ",") : "");
  const [pesos, setPesos] = useState(actual.kind === "fixedPerDay" ? String(actual.value) : "");
  const [dias, setDias] = useState(actual.reminderDays);
  const [error, setError] = useState<string>();

  const max = actual.maxMonthlyPercent;
  const valor = kind === "monthlyPercent" ? Number(porcentaje.replace(",", ".")) : Number(pesos);
  const limite = max === null ? 0 : (EJEMPLO.saldo * max * EJEMPLO.dias) / 3000;
  const ejemplo = Math.round(Math.min(kind === "monthlyPercent" ? (EJEMPLO.saldo * valor * EJEMPLO.dias) / 3000 : valor * EJEMPLO.dias, limite));

  function enviar(e: FormEvent) {
    e.preventDefault();
    if (kind !== "off" && !(valor > 0)) {
      setError(t("valueRequired"));
      document.getElementById("valor-mora")?.focus();
      return;
    }
    setError(undefined);
    guardar.mutate(
      { kind, value: kind === "off" ? undefined : valor, reminderDays: dias },
      {
        onError: (err) => {
          const campo = fieldErrors(err, { value: "valor" }).valor;
          setError(campo);
          if (campo) document.getElementById("valor-mora")?.focus();
        },
      },
    );
  }

  const cambio = () => {
    setError(undefined);
    guardar.reset();
  };

  return (
    <form noValidate onSubmit={enviar} className="flex flex-col gap-6">
      <Banner tone="warning">{t("legal")}</Banner>
      <Panel title={t("chargeTitle")}>
        <div className="flex max-w-reading flex-col gap-6">
          <Segmented<LateInterestKind>
            label={t("kindLabel")}
            value={kind}
            onChange={(k) => {
              setKind(k);
              cambio();
            }}
            options={[
              { value: "off", label: t("kind.off") },
              { value: "monthlyPercent", label: t("kind.monthlyPercent") },
              { value: "fixedPerDay", label: t("kind.fixedPerDay") },
            ]}
          />
          {kind === "monthlyPercent" && (
            <Field
              id="valor-mora"
              label={t("percentLabel")}
              help={max === null ? undefined : t("percentHelp", { max })}
              inputMode="decimal"
              value={porcentaje}
              error={error}
              onChange={(e) => {
                setPorcentaje(e.target.value.replace(/[^\d.,]/g, ""));
                cambio();
              }}
            />
          )}
          {kind === "fixedPerDay" && (
            <MoneyField
              id="valor-mora"
              label={t("fixedLabel")}
              help={max === null ? undefined : t("fixedHelp", { max })}
              value={pesos}
              error={error}
              onValueChange={(v) => {
                setPesos(v);
                cambio();
              }}
            />
          )}
          {kind === "off" ? (
            <p className="type-body-sm text-text-secondary">{t("offHelp")}</p>
          ) : max === null ? (
            <Banner tone="warning">{t("noLimit")}</Banner>
          ) : ejemplo > 0 ? (
            <p className="type-body-sm text-text-secondary">
              {t("example", { base: formatCOP(EJEMPLO.saldo), days: EJEMPLO.dias, amount: formatCOP(ejemplo) })}
            </p>
          ) : null}
          {actual.startsOn && <p className="type-body-sm text-text-secondary">{t("since", { date: fechaConAnio(actual.startsOn) })}</p>}
        </div>
      </Panel>
      <Panel title={t("reminderTitle")}>
        <Select
          label={t("reminderLabel")}
          help={t("reminderHelp")}
          className="max-w-reading"
          controlClassName="tablet:max-w-filter"
          value={dias}
          onChange={(e) => {
            setDias(Number(e.target.value));
            cambio();
          }}
        >
          {[...new Set([...DIAS, actual.reminderDays])].sort((a, b) => a - b).map((d) => (
            <option key={d} value={d}>{t("days", { count: d })}</option>
          ))}
        </Select>
      </Panel>
      {guardar.isError && !error && (
        <Banner tone="error" live>{isApiError(guardar.error) && guardar.error.status === 409 ? t("noLimit") : t("saveError")}</Banner>
      )}
      {guardar.isSuccess && <Banner tone="info" live>{t("saved")}</Banner>}
      <Button type="submit" loading={guardar.isPending} className="self-start">{t("save")}</Button>
    </form>
  );
}
