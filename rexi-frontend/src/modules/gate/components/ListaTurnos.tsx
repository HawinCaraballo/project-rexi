"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Estado } from "@/components/ui/Estado";
import { Pagination } from "@/components/ui/Pagination";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { useStaffComplex } from "@/modules/staff/hooks/useStaff";
import { useShifts } from "../hooks/useShift";
import type { GateShiftRow } from "../types";

const POR_PAGINA = 20;
const cuando = (iso: string) => `${fechaCorta(iso)}, ${horaCorta(iso)}`;

/** A8 Portería › Turnos: quién estuvo en la caseta y cómo se cerró. `estado` es el de la barra del prototipo. */
export function ListaTurnos({ estado = "normal" }: { estado?: string }) {
  const t = useTranslations("turnos");
  const [pag, setPag] = useState(1);
  const q = useShifts(useStaffComplex(), pag, POR_PAGINA, estado === "normal");

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("listFailed")}
      </Banner>
    );

  const columnas: Column<GateShiftRow>[] = [
    { key: "vigilante", header: t("cols.guard"), mobile: "title", render: (x) => x.guard },
    {
      key: "estado",
      header: t("cols.state"),
      mobile: "status",
      render: (x) => <Estado tono={x.closedAt ? "cerrado" : "bien"}>{t(`closure.${x.closure ?? "open"}`)}</Estado>,
    },
    { key: "abrio", header: t("cols.opened"), render: (x) => cuando(x.openedAt) },
    { key: "cerro", header: t("cols.closed"), render: (x) => (x.closedAt ? cuando(x.closedAt) : null) },
  ];
  const cargando = estado === "cargando" || (estado === "normal" && !q.data);

  return (
    <div className="flex flex-col gap-4">
      <DataTable
        caption={t("caption")}
        columns={columnas}
        rows={estado === "vacio" ? [] : (q.data?.items ?? [])}
        rowKey={(x) => x.id}
        loading={cargando}
        empty={<EmptyState title={t("empty.title")} description={t("empty.description")} />}
      />
      <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "normal" ? (q.data?.totalCount ?? 0) : 0} onChange={setPag} label={t("pages")} />
    </div>
  );
}
