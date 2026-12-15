"use client";

import { useMemo, useState } from "react";
import { CloudArrowUp } from "@phosphor-icons/react";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { AHORA, conjunto, visitasAdentro, type Visita } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Tag } from "@/components/ui/Status";
import { UndoToast } from "@/components/ui/UndoToast";
import { duracion, horaCorta } from "@/lib/fechas";
import { actualizarDemo, idDemo, useDemo } from "@/lib/demo/store";
import { USE_DEMO_DATA } from "@/lib/constants";
import { AdentroApi } from "./AdentroApi";

type Fila = { visita: Visita; vencida: boolean };

/** Tiempo restante; las frecuentes vencen al final de su franja de hoy. */
function fin(v: Visita): string | undefined {
  return v.fin ?? (v.franja ? `${AHORA.slice(0, 10)}T${v.franja.hasta}:00-05:00` : undefined);
}

const columnas = (enCola: Set<string>): Column<Fila>[] => [
  { key: "nombre", header: "Visitante", mobile: "title", render: (f) => f.visita.nombreVisitante },
  {
    key: "tiempo",
    header: "Tiempo",
    mobile: "status",
    render: (f) => {
      // E5: sin conexión, la salida queda en cola en este equipo y se envía al volver internet.
      if (enCola.has(f.visita.id))
        return (
          <span className="inline-flex items-center gap-1 type-body-sm">
            <CloudArrowUp size={16} aria-hidden />
            Salida en cola
          </span>
        );
      const hasta = fin(f.visita);
      if (!hasta) return null;
      return f.vencida ? <Tag tone="error">Vencida hace {duracion(hasta, AHORA)}</Tag> : <span className="type-body-sm">Quedan {duracion(AHORA, hasta)}</span>;
    },
  },
  { key: "unidad", header: "Unidad", render: (f) => f.visita.unidadId },
  { key: "placa", header: "Placa", render: (f) => f.visita.placa ?? "A pie" },
  { key: "entrada", header: "Entrada", render: (f) => horaCorta(f.visita.entrada!) },
];

export function Adentro({ estado }: { estado: string }) {
  return USE_DEMO_DATA ? <AdentroDemo estado={estado} /> : <AdentroApi />;
}

function AdentroDemo({ estado }: { estado: string }) {
  // Las visitas adentro salen del almacén de la demo: las entradas que registra Buscar aparecen aquí.
  const demo = useDemo();
  const filas = useMemo<Fila[]>(
    () => (estado === "vacio" ? [] : visitasAdentro(AHORA, demo.visitas).toSorted((a, b) => Number(b.vencida) - Number(a.vencida))),
    [estado, demo.visitas],
  );
  const [salio, setSalio] = useState<{ fila: Fila; evento: string } | null>(null);
  const [enCola, setEnCola] = useState<Set<string>>(new Set());
  const offline = estado === "sin-conexion";
  const ocupados = filas.filter((f) => f.visita.placa && !enCola.has(f.visita.id)).length;
  const vencidas = filas.filter((f) => f.vencida).length;

  if (estado === "error")
    return <Banner tone="error" action={<ButtonLink href="/porteria/adentro" size="sm" variant="secondary">Reintentar</ButtonLink>}>No pudimos cargar la lista. Lo registrado está guardado.</Banner>;
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/porteria/adentro" />;

  return (
    <>
      {/* E5 (F9): sin conexión la portería sigue con la lista descargada. */}
      {offline && <SinConexion pendientes={enCola.size} />}
      <dl className="flex flex-wrap gap-x-8 gap-y-2 type-body-sm" aria-live="polite">
        <div className="flex gap-2">
          <dt className="text-text-secondary">Cupos de visitantes</dt>
          <dd className="font-medium tabular-nums">
            {ocupados} de {conjunto.reglas.cupoParqueaderoVisitantes} ocupados
          </dd>
        </div>
      </dl>
      {vencidas > 0 && <Banner tone="warning">Las visitas vencidas no se sancionan. Ya se avisó al residente, que puede extenderlas hasta 24 horas desde la entrada.</Banner>}
      <DataTable pageSize={20}
        caption="Visitantes en el conjunto ahora"
        columns={columnas(enCola)}
        rows={filas}
        loading={estado === "cargando"}
        rowKey={(f) => f.visita.id}
        actions={(f) =>
          enCola.has(f.visita.id) ? null : (
          <Button
            size="sm"
            variant="secondary"
            onClick={() => {
              if (offline) {
                setEnCola((s) => new Set(s).add(f.visita.id));
                return;
              }
              // La salida queda en la visita y en la bitácora del almacén.
              const v = f.visita;
              const evento = idDemo("ev");
              actualizarDemo((d) => ({
                ...d,
                visitas: d.visitas.map((x) => (x.id === v.id ? { ...x, salida: AHORA } : x)),
                eventos: [{ id: evento, hora: AHORA, tipo: "salida", quien: `${v.nombreVisitante} | QR`, unidad: v.unidadId }, ...d.eventos],
              }));
              setSalio({ fila: f, evento });
            }}
          >
            Registrar salida <span className="sr-only">de {f.visita.nombreVisitante}</span>
          </Button>
          )
        }
        empty={<EmptyState title="No hay visitantes adentro" description="Cuando registres una entrada en Buscar, aparece aquí." />}
      />
      <UndoToast
        duracion={10000}
        open={Boolean(salio)}
        message={salio ? `Salida de ${salio.fila.visita.nombreVisitante} registrada${salio.fila.visita.placa ? ". Se liberó el cupo" : ""}.` : ""}
        onClose={() => setSalio(null)}
        onUndo={() => {
          if (salio) {
            const { fila, evento } = salio;
            actualizarDemo((d) => ({
              ...d,
              visitas: d.visitas.map((x) => (x.id === fila.visita.id ? { ...x, salida: undefined } : x)),
              eventos: d.eventos.filter((e) => e.id !== evento),
            }));
          }
          setSalio(null);
        }}
      />
    </>
  );
}
