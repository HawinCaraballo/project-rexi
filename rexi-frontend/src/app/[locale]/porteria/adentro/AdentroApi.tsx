"use client";

import { useState } from "react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Tag } from "@/components/ui/Status";
import { UndoToast } from "@/components/ui/UndoToast";
import { duracion, horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useGateInside, useGateRefresh, useGateSummary, useGateUndo } from "@/modules/gate/hooks/useGate";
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

/** B2 «En el conjunto» contra la API: visitas adentro y salida desde la lista. Dato pendiente: sin conexión y cola (E09). */
export function AdentroApi() {
  const listo = useRequireSession();
  const q = useGateInside(listo);
  const resumen = useGateSummary(listo);
  const refrescar = useGateRefresh();
  const deshacer = useGateUndo();
  const [ahora] = useState(() => new Date().toISOString());
  const [salio, setSalio] = useState<{ fila: GateInside; evento: string } | null>(null);
  const [trabajando, setTrabajando] = useState<string | null>(null);
  const [fallo, setFallo] = useState(false);

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No pudimos cargar la lista. Lo registrado está guardado.
      </Banner>
    );
  const filas = q.data ?? [];
  const vencidas = filas.filter((f) => f.expired).length;

  return (
    <>
      {fallo && <Banner tone="error">No se pudo registrar. Revisa tu conexión e intenta de nuevo.</Banner>}
      <dl className="flex flex-wrap gap-x-8 gap-y-2 type-body-sm" aria-live="polite">
        <div className="flex gap-2">
          <dt className="text-text-secondary">Cupos de visitantes</dt>
          <dd className="font-medium tabular-nums">{resumen.data ? `${resumen.data.parkingUsed} de ${resumen.data.parkingTotal} ocupados` : "–"}</dd>
        </div>
      </dl>
      {vencidas > 0 && <Banner tone="warning">Las visitas vencidas no se sancionan. Ya se avisó al residente, que puede extenderlas hasta 24 horas desde la entrada.</Banner>}
      <DataTable
        pageSize={20}
        caption="Visitantes en el conjunto ahora"
        columns={columnas(ahora)}
        rows={filas}
        loading={!q.data}
        rowKey={(f) => f.id}
        actions={(f) => (
          <Button
            size="sm"
            variant="secondary"
            loading={trabajando === f.id}
            onClick={() => {
              setTrabajando(f.id);
              setFallo(false);
              gateService.move(false, "visit", f.id).then(
                (ev) => {
                  setTrabajando(null);
                  setSalio({ fila: f, evento: ev.id });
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
        message={salio ? `Salida de ${salio.fila.name} registrada${salio.fila.usesParking ? ". Se liberó el cupo" : ""}.` : ""}
        onClose={() => setSalio(null)}
        onUndo={() => {
          if (salio) deshacer.mutate(salio.evento);
          setSalio(null);
        }}
      />
    </>
  );
}
