"use client";

import { useState } from "react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { fechaConAnio, horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { useRuleHistory } from "@/modules/rules/hooks/useRules";
import type { RuleChangeRow } from "@/modules/rules/types";

const POR_PAGINA = 20;

const columnas: Column<RuleChangeRow>[] = [
  { key: "regla", header: "Regla", mobile: "title", render: (c) => c.rule },
  { key: "cambio", header: "Cambio", render: (c) => c.change },
  {
    key: "fecha",
    header: "Fecha",
    render: (c) => `${fechaConAnio(c.at)}, ${horaCorta(c.at)}`,
  },
  { key: "quien", header: "Quién", render: (c) => c.by },
];

/** CU-1.09.05: historial de reglas, solo lectura. */
export function HistorialApi() {
  useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const q = useRuleHistory(complexId);
  const [pag, setPag] = useState(1);
  const filas = q.data ?? [];
  if (q.isError && !q.data)
    return (
      <Banner
        tone="error"
        action={
          <Button
            size="sm"
            variant="secondary"
            onClick={() => void q.refetch()}
          >
            Reintentar
          </Button>
        }
      >
        No se pudo cargar el historial. Revisa la conexión e intenta de nuevo.
      </Banner>
    );
  return (
    <div className="flex flex-col gap-4">
      <DataTable
        caption="Cambios de las reglas"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(c) => c.id}
        loading={!q.data}
        empty={
          <EmptyState
            title="Aún no hay cambios"
            description="Cuando actives o cambies una regla, queda aquí."
          />
        }
      />
      <Pagination
        page={pag}
        pageSize={POR_PAGINA}
        total={filas.length}
        onChange={setPag}
        label="Páginas del historial"
      />
    </div>
  );
}
