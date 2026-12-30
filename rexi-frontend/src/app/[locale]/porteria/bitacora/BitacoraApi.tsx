"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState } from "@/components/ui/DataTable";
import { Select } from "@/components/ui/Field";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useGateLog } from "@/modules/gate/hooks/useGate";
import { useCaseta } from "@/modules/gate/offline/caseta";
import { bitacoraLocal } from "@/modules/gate/offline/local";
import type { GateEvent, GateEventKind } from "@/modules/gate/types";
import { columnas, horaDe } from "./Bitacora";
import { CerrarTurno } from "./CerrarTurno";
import { textoEvento, type Evento } from "./datos";

const POR_PAGINA = 20;

/** Un turno puede ser de día o de noche: la hora se filtra por parte del día. */
const franjas = [
  { value: "todas", label: "Todo el turno", desde: 0, hasta: 24 },
  { value: "madrugada", label: "0:00 a 6:00", desde: 0, hasta: 6 },
  { value: "manana", label: "6:00 a 12:00", desde: 6, hasta: 12 },
  { value: "tarde", label: "12:00 a 18:00", desde: 12, hasta: 18 },
  { value: "noche", label: "18:00 a 24:00", desde: 18, hasta: 24 },
];

export const aTipo: Record<GateEventKind, Evento["tipo"]> = {
  entry: "entrada",
  exit: "salida",
  denied: "negada",
  resident: "residente",
  correction: "correccion",
  emergency: "urgencia",
  parcel: "encomienda",
};

/** Hora ISO con la zona de Bogotá (-05:00), para que el filtro por hora lea la hora local. */
const enBogota = (iso: string) => `${new Date(new Date(iso).getTime() - 5 * 3600_000).toISOString().slice(0, 19)}-05:00`;

const aEvento = (e: GateEvent): Evento => ({ id: e.id, hora: enBogota(e.at), tipo: aTipo[e.kind], quien: e.who, unidad: e.unit, nota: e.note ?? undefined, sinConexion: e.offline });

/**
 * B4 Bitácora contra la API (CU-1.05.11 y CU-1.09.10): lo registrado en la portería desde que recibió el turno, solo lectura.
 * Lo que aún no sube (CU-1.09.11) va primero, con «Por sincronizar».
 * *Supuesto*: con dos vigilantes a la vez, cada uno ve lo que registran los dos.
 */
export function BitacoraApi() {
  const listo = useRequireSession();
  const t = useTranslations("caseta");
  const { lista, cola, sinConexion } = useCaseta();
  const q = useGateLog(listo && !sinConexion, true);
  const [pag, setPag] = useState(1);
  const [franja, setFranja] = useState("todas");
  const [tipo, setTipo] = useState<"todos" | Evento["tipo"]>("todos");
  const f = franjas.find((x) => x.value === franja)!;

  if (q.isError && !q.data && !sinConexion)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No pudimos cargar la bitácora. Lo registrado está guardado.
      </Banner>
    );
  const enNube = (q.data ?? []).map((e) => {
    const revision = e.review && t(e.reviewed ? "reviewDone" : "reviewPending", { reason: e.review });
    return { ...aEvento(e), nota: [e.note, revision].filter(Boolean).join(". ") || undefined };
  });
  const porSubir = listo ? bitacoraLocal(lista, cola).map((e) => ({ ...aEvento(e), porSincronizar: true })) : [];
  const filas = [...porSubir, ...enNube].filter((e) => horaDe(e.hora) >= f.desde && horaDe(e.hora) < f.hasta && (tipo === "todos" || e.tipo === tipo));

  return (
    <>
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap gap-4">
        <Select label="Hora" value={franja} onChange={(e) => { setFranja(e.target.value); setPag(1); }} className="w-full tablet:max-w-filter">
          {franjas.map((x) => (
            <option key={x.value} value={x.value}>
              {x.label}
            </option>
          ))}
        </Select>
        <Select label="Qué pasó" value={tipo} onChange={(e) => { setTipo(e.target.value as typeof tipo); setPag(1); }} className="w-full tablet:max-w-filter">
          <option value="todos">Todo</option>
          {(Object.keys(textoEvento) as Evento["tipo"][]).map((t) => (
            <option key={t} value={t}>
              {textoEvento[t]}
            </option>
          ))}
        </Select>
      </div>
      <DataTable
        caption="Registros del turno"
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(e) => e.id}
        loading={!q.data && !sinConexion}
        empty={
          franja !== "todas" || tipo !== "todos" ? (
            <EmptyState title="Nada con esos filtros" />
          ) : (
            <EmptyState title="Aún no hay registros en tu turno" description="Cada entrada, salida o entrada negada queda aquí a tu nombre." />
          )
        }
      />
      <Pagination page={pag} pageSize={POR_PAGINA} total={q.data || sinConexion ? filas.length : 0} onChange={setPag} label="Páginas de la bitácora" />
    </div>
    <CerrarTurno />
    </>
  );
}
