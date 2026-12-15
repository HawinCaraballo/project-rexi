"use client";

import { useState } from "react";
import { BarraLista } from "@/components/ui/BarraLista";
import { Filtrar } from "@/components/ui/Filtrar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tag } from "@/components/ui/Status";
import { fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { usePqrsInbox } from "@/modules/pqrs/hooks/usePqrs";
import {
  categoriaDe,
  estadoDe,
  pendienteApi,
  textoPlazoApi,
  tipoDe,
  type PqrsRow,
} from "@/modules/pqrs/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { textoEstado, textoTipo } from "../../residente/pqrs/datos";

const POR_PAGINA = 20;
type Mostrar = "por-responder" | "respondidas" | "cerradas" | "todas";
type FiltroPlazo = "todos" | "dueSoon" | "overdue";

const sobre: Record<string, string> = {
  ruido: " por ruido",
  mantenimiento: " de mantenimiento",
  seguridad: " de seguridad",
  cobro: " de cobro",
  otro: "",
};
/** «Reclamo de cobro», «Queja por ruido». */
export const quePqrsApi = (p: Pick<PqrsRow, "type" | "category">) =>
  `${textoTipo[tipoDe[p.type]]}${sobre[categoriaDe[p.category]]}`;

const columnas: Column<PqrsRow>[] = [
  {
    key: "numero",
    header: "PQRS",
    mobile: "title",
    render: (p) => <span className="font-medium">{p.number}</span>,
  },
  {
    key: "plazo",
    header: "Plazo",
    mobile: "status",
    // Un plazo holgado es un dato, no un estado: va en texto. Solo «por vencer» y «vencida» llevan chip.
    render: (p) =>
      !pendienteApi(p) || !p.deadline ? (
        textoEstado[estadoDe[p.status]]
      ) : p.deadline.state === "overdue" ? (
        <Tag tone="error">{textoPlazoApi(p.deadline, fechaCorta)}</Tag>
      ) : p.deadline.state === "dueSoon" ? (
        <Tag tone="aviso">{textoPlazoApi(p.deadline, fechaCorta)}</Tag>
      ) : (
        textoPlazoApi(p.deadline, fechaCorta)
      ),
  },
  { key: "unidad", header: "Unidad", render: (p) => p.unit },
  { key: "que", header: "Qué", render: quePqrsApi },
  { key: "fecha", header: "Radicada", render: (p) => fechaCorta(p.createdAt) },
  {
    key: "estado",
    header: "Estado",
    render: (p) =>
      p.reopened
        ? `${textoEstado[estadoDe[p.status]]}, reabierta`
        : textoEstado[estadoDe[p.status]],
  },
  {
    key: "responsable",
    header: "Responsable",
    render: (p) => p.responsible ?? "",
  },
];

const opcionesMostrar: { value: Mostrar; label: string }[] = [
  { value: "por-responder", label: "Por responder" },
  { value: "respondidas", label: "Respondidas" },
  { value: "cerradas", label: "Cerradas" },
  { value: "todas", label: "Todas" },
];

const opcionesPlazo: { value: FiltroPlazo; label: string }[] = [
  { value: "todos", label: "Cualquier plazo" },
  { value: "dueSoon", label: "Por vencer" },
  { value: "overdue", label: "Vencidas" },
];

/** A6 PQRS con la API (CU-1.08.06): la más antigua arriba y el aviso de vencidas. */
export function BandejaApi() {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const q = usePqrsInbox(listo ? complexId : null);
  const [mostrar, setMostrar] = useState<Mostrar>("por-responder");
  const [filtro, setFiltro] = useState<FiltroPlazo>("todos");
  const [pag, setPag] = useState(1);
  const lista = q.data ?? [];

  const filas = lista
    .filter((p) =>
      mostrar === "por-responder"
        ? pendienteApi(p)
        : mostrar === "respondidas"
          ? p.status === "answered"
          : mostrar === "cerradas"
            ? p.status === "closed"
            : true,
    )
    .filter(
      (p) =>
        filtro === "todos" || (pendienteApi(p) && p.deadline?.state === filtro),
    );
  const vencidas = lista.filter(
    (p) => pendienteApi(p) && p.deadline?.state === "overdue",
  ).length;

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
        No se pudieron cargar las PQRS. Revisa la conexión e intenta de nuevo.
      </Banner>
    );

  return (
    <>
      <BarraLista
        alinear="centro"
        filtro={
          <Filtrar
            grupos={[
              {
                label: "Mostrar",
                options: opcionesMostrar,
                value: mostrar,
                porDefecto: "por-responder",
                onChange: (v) => {
                  setMostrar(v as Mostrar);
                  setPag(1);
                },
              },
              {
                label: "Plazo",
                options: opcionesPlazo,
                value: filtro,
                porDefecto: "todos",
                onChange: (v) => {
                  setFiltro(v as FiltroPlazo);
                  setPag(1);
                },
              },
            ]}
          />
        }
      >
        {vencidas > 0 && (
          <Banner tone="error">
            {vencidas === 1
              ? "1 PQRS se venció"
              : `${vencidas} PQRS se vencieron`}
            . Respóndelas primero.
          </Banner>
        )}
      </BarraLista>
      <DataTable
        caption="Bandeja de PQRS, de la más antigua a la más reciente"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(p) => p.id}
        loading={!q.data}
        rowHref={(p) => `/administradora/pqrs/detalle?id=${p.id}`}
        actions={(p) => (
          <ButtonLink
            href={`/administradora/pqrs/detalle?id=${p.id}`}
            size="sm"
            variant="ghost"
          >
            {pendienteApi(p) ? "Responder" : "Ver"}{" "}
            <span className="sr-only">{p.number}</span>
          </ButtonLink>
        )}
        empty={
          mostrar === "por-responder" && filtro === "todos" ? (
            <EmptyState
              title="Nada por responder"
              description="Las PQRS nuevas y las reabiertas llegan aquí."
            />
          ) : (
            <EmptyState title="No hay PQRS con ese filtro" />
          )
        }
      />
      <Pagination
        page={pag}
        pageSize={POR_PAGINA}
        total={filas.length}
        onChange={setPag}
        label="Páginas de PQRS"
      />
    </>
  );
}
