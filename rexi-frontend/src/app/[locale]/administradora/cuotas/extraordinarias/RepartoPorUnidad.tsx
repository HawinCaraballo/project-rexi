"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, type Column } from "@/components/ui/DataTable";
import { isApiError } from "@/lib/apiErrors";
import { formatCOP } from "@/lib/format";
import { useExtraordinaryPreview } from "@/modules/finance/hooks/useFees";
import type { ExtraordinaryPreview } from "@/modules/finance/types";
import { unitLabel } from "@/modules/residential/types";

type Fila = ExtraordinaryPreview["rows"][number];

/**
 * Cuánto pagaría cada unidad con un reparto por coeficiente, antes de guardar (tarea 5.1). Lo calcula la API con la misma
 * regla que al crear. Quien lo usa le pone `key` con el valor: si cambia, la lista se cierra y no muestra un reparto viejo.
 */
export function RepartoPorUnidad({ complexId, amount }: { complexId: string; amount: number }) {
  const t = useTranslations("extraordinarias.shares");
  const [abierto, setAbierto] = useState(false);
  const q = useExtraordinaryPreview(complexId, "byCoefficient", amount, abierto);

  if (!abierto)
    return (
      <div>
        <Button size="sm" variant="secondary" onClick={() => setAbierto(true)}>
          {t("show")}
        </Button>
      </div>
    );

  if (q.isError)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" loading={q.isFetching} onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {isApiError(q.error) && q.error.status === 409 ? [q.error.title, q.error.detail].filter(Boolean).join(". ") : t("failed")}
      </Banner>
    );

  const columnas: Column<Fila>[] = [
    { key: "unidad", header: t("unit"), mobile: "title", render: (f) => unitLabel(f) },
    { key: "valor", header: t("amount"), numeric: true, emphasis: true, render: (f) => formatCOP(f.amount) },
  ];
  return (
    <div className="flex flex-col gap-2">
      <DataTable caption={t("caption")} columns={columnas} rows={q.data?.rows ?? []} rowKey={(f) => f.unitId} loading={!q.data} pageSize={5} />
      <p role="status" className="type-body-sm text-text-secondary tabular-nums">
        {q.data ? t("summary", { count: q.data.rows.length, total: formatCOP(q.data.totalAmount) }) : null}
      </p>
    </div>
  );
}
