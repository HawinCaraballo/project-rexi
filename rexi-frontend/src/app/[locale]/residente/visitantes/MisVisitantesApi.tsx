"use client";

import { useState } from "react";
import { Plus, QrCode } from "@phosphor-icons/react";
import { BarraLista } from "@/components/ui/BarraLista";
import { Filtrar } from "@/components/ui/Filtrar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyVisits } from "@/modules/visitors/hooks/useVisits";
import type { Visit } from "@/modules/visitors/types";
import type { ApiError } from "@/types/api";
import { SinAccesoRol } from "../rol";
import { filtros } from "./MisVisitantes";
import { textoEstado, vigencia, type Grupo } from "./visitas";
import { aEstadoQR, aVisita, deGrupo, hoyBogota } from "./visitas-api";

const columns = (hoy: string): Column<Visit>[] => [
  { key: "nombre", header: "Visitante", mobile: "title", render: (v) => v.visitorName },
  {
    key: "estado",
    header: "Estado",
    mobile: "status",
    render: (v) => {
      if (v.enteredAt && !v.exitedAt) return v.status === "expired" ? "Vencida, sigue adentro" : `Adentro desde ${horaCorta(v.enteredAt)}`;
      return textoEstado[aEstadoQR[v.status]];
    },
  },
  { key: "vigencia", header: "Vigencia", render: (v) => vigencia(aVisita(v), hoy) },
  { key: "placa", header: "Vehículo", render: (v) => v.plate ?? "A pie" },
];

/** C4 Mis visitantes contra la API (CU-1.04.07): solo las de la unidad. */
export function MisVisitantesApi() {
  const listo = useRequireSession();
  const [filtro, setFiltro] = useState<Grupo>("proximos");
  const q = useMyVisits(listo, deGrupo[filtro]);
  const todas = useMyVisits(listo);
  const [hoy] = useState(hoyBogota);

  // E6: el propietario que no vive en la unidad no registra visitantes (F6); la API responde 403.
  if ((q.error as ApiError | null)?.status === 403) return <SinAccesoRol titulo="Solo quien vive en la unidad registra visitantes" volver="/residente/inicio" />;
  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No pudimos cargar tus visitantes. Revisa tu conexión e intenta de nuevo.
      </Banner>
    );
  const vacio = todas.data?.length === 0;

  return (
    <>
      <BarraLista alinear="centro" filtro={<Filtrar grupos={[{ label: "Mostrar", options: filtros, value: filtro, onChange: (v) => setFiltro(v as Grupo), porDefecto: "proximos" }]} />}>
        <ButtonLink href="/residente/visitantes/nuevo" icon={Plus} block>
          Registrar visitante
        </ButtonLink>
      </BarraLista>
      <DataTable
        pageSize={20}
        layout="cards"
        caption="Mis visitantes"
        columns={columns(hoy)}
        rows={q.data ?? []}
        loading={!q.data}
        rowKey={(v) => v.id}
        actions={(v) =>
          v.group === "expired" ? null : (
            <ButtonLink href={`/residente/visitantes/${v.id}`} size="sm" variant="ghost" icon={QrCode}>
              Ver QR <span className="sr-only">de {v.visitorName}</span>
            </ButtonLink>
          )
        }
        empty={
          <EmptyState
            title={vacio ? "Aún no tienes visitantes" : "No hay visitantes en este filtro"}
            description={vacio ? "Registra a quien te visita y compártele el QR para entrar sin esperar." : "Cambia el filtro para ver tus otros visitantes."}
          />
        }
      />
    </>
  );
}
