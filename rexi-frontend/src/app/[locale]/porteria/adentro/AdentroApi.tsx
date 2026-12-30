"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Tag } from "@/components/ui/Status";
import { UndoToast } from "@/components/ui/UndoToast";
import { duracion, horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useGateInside, useGateRefresh, useGateSummary, useGateUndo } from "@/modules/gate/hooks/useGate";
import { useCaseta } from "@/modules/gate/offline/caseta";
import { adentroLocal } from "@/modules/gate/offline/local";
import { registrar, type Registrado } from "@/modules/gate/offline/registrar";
import { gateService } from "@/modules/gate/services/gateService";
import type { GateInside } from "@/modules/gate/types";

const columnas = (ahora: string): Column<GateInside>[] => [
  { key: "nombre", header: "Visitante", mobile: "title", render: (f) => f.name },
  {
    key: "tiempo",
    header: "Tiempo",
    mobile: "status",
    render: (f) => {
      if (!f.until) return null;
      return f.expired ? <Tag tone="error">Vencida hace {duracion(f.until, ahora)}</Tag> : <span className="type-body-sm">Quedan {duracion(ahora, f.until)}</span>;
    },
  },
  { key: "unidad", header: "Unidad", render: (f) => f.unit },
  { key: "placa", header: "Placa", render: (f) => f.plate ?? "A pie" },
  { key: "entrada", header: "Entrada", render: (f) => horaCorta(f.enteredAt) },
];

/** B2 «En el conjunto» contra la API: visitas adentro y salida desde la lista. Sin conexión (CU-1.09.11), quien está adentro según la lista descargada y la cola; la salida queda en cola. */
export function AdentroApi() {
  const listo = useRequireSession();
  const t = useTranslations("caseta");
  const { lista, cola, sinConexion, quitar } = useCaseta();
  const q = useGateInside(listo && !sinConexion);
  const resumen = useGateSummary(listo);
  const refrescar = useGateRefresh();
  const deshacer = useGateUndo();
  const [ahora] = useState(() => new Date().toISOString());
  const [salio, setSalio] = useState<{ fila: GateInside; r: Registrado } | null>(null);
  const [trabajando, setTrabajando] = useState<string | null>(null);
  const [fallo, setFallo] = useState(false);

  const locales = sinConexion ? adentroLocal(lista, cola) : null;
  if (q.isError && !q.data && !locales)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No pudimos cargar la lista. Lo registrado está guardado.
      </Banner>
    );
  const filas = locales ?? q.data ?? [];
  const enCola = new Set(locales?.filter((f) => f.salida).map((f) => f.id));
  const vencidas = filas.filter((f) => f.expired).length;

  return (
    <>
      {fallo && <Banner tone="error">No se pudo registrar. Revisa tu conexión e intenta de nuevo.</Banner>}
      <dl className="flex flex-wrap gap-x-8 gap-y-2 type-body-sm" aria-live="polite">
        <div className="flex gap-2">
          <dt className="text-text-secondary">Cupos de visitantes</dt>
          <dd className="font-medium tabular-nums">{resumen.data && !sinConexion ? `${resumen.data.parkingUsed} de ${resumen.data.parkingTotal} ocupados` : "–"}</dd>
        </div>
      </dl>
      {vencidas > 0 && <Banner tone="warning">Las visitas vencidas no se sancionan. Ya se avisó al residente, que puede extenderlas hasta 24 horas desde la entrada.</Banner>}
      <DataTable
        pageSize={20}
        caption="Visitantes en el conjunto ahora"
        columns={columnas(ahora)}
        rows={filas}
        loading={!q.data && !locales}
        rowKey={(f) => f.id}
        actions={(f) => enCola.has(f.id) ? <span className="type-body-sm text-text-secondary">{t("exitQueued")}</span> : (
          <Button
            size="sm"
            variant="secondary"
            loading={trabajando === f.id}
            onClick={() => {
              setTrabajando(f.id);
              setFallo(false);
              registrar({ kind: "visitExit", refId: f.id, unitId: lista?.units.find((u) => u.label === f.unit)?.id, name: f.name }, (localId) => gateService.move(false, "visit", f.id, localId)).then(
                (r) => {
                  setTrabajando(null);
                  setSalio({ fila: f, r });
                  refrescar();
                },
                () => {
                  setTrabajando(null);
                  setFallo(true);
                  refrescar();
                },
              );
            }}
          >
            Registrar salida <span className="sr-only">de {f.name}</span>
          </Button>
        )}
        empty={<EmptyState title="No hay visitantes adentro" description="Cuando registres una entrada en Buscar, aparece aquí." />}
      />
      <UndoToast
        duracion={10000}
        open={Boolean(salio)}
        message={salio ? `Salida de ${salio.fila.name} registrada${salio.r.local ? `. ${t("savedHere")}` : salio.fila.usesParking ? ". Se liberó el cupo" : ""}.` : ""}
        onClose={() => setSalio(null)}
        onUndo={
          salio && (!salio.r.local || salio.r.deshacer)
            ? () => {
                if (salio.r.local) quitar([salio.r.localId]);
                else deshacer.mutate(salio.r.evento.id);
                setSalio(null);
              }
            : undefined
        }
      />
    </>
  );
}
