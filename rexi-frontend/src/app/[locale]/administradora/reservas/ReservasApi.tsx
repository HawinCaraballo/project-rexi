"use client";

import { useState } from "react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Calendario } from "@/components/ui/Calendario";
import { Radio } from "@/components/ui/Choice";
import { Combobox } from "@/components/ui/Combobox";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { ErrorAccion } from "@/components/ui/Estados";
import { sumarMes } from "@/components/ui/Fecha";
import { FieldNote, TextArea } from "@/components/ui/Field";
import { useSalida } from "@/components/ui/Movimiento";
import { Tag } from "@/components/ui/Status";
import { Tabs } from "@/components/ui/Tabs";
import { UndoToast } from "@/components/ui/UndoToast";
import { iconoDeZona } from "@/components/ui/iconos";
import { isApiError } from "@/lib/apiErrors";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import {
  useAdminZones,
  useBookingCalendar,
  useDecideBooking,
  usePendingBookings,
  useRefreshBookings,
  type BookingDecision,
} from "@/modules/bookings/hooks/useBookings";
import { A_ESTADO, claveZona, type Booking } from "@/modules/bookings/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import {
  fechaDia,
  sumarDiasISO,
  textoEstadoReserva,
  textoHora,
} from "../../residente/reservas/datos";

type Vista = "pendientes" | "calendario";
const motivos = [
  "La zona está en mantenimiento esa fecha",
  "Supera la capacidad de la zona",
  "El reglamento no permite ese uso",
];

const hoy = () =>
  new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" });
const quien = (r: Booking) =>
  `${r.unit} | ${r.bookedBy.split(" ").slice(0, 2).join(" ")}`;
const bloque = (r: Booking) => `${textoHora(r.hour)} a ${textoHora(r.endHour)}`;
/** Se cancela sola 24 horas antes: el día anterior a la misma hora. */
const vence = (r: Booking) => sumarDiasISO(r.date, -1);

const columnasPendientes: Column<Booking>[] = [
  {
    key: "zona",
    header: "Zona",
    mobile: "title",
    iconFor: (r) => iconoDeZona(claveZona(r.zone)),
    render: (r) => r.zone,
  },
  {
    key: "vence",
    header: "Responde antes del",
    mobile: "status",
    // Menos de 24 h para cancelarse sola: el único caso con color.
    render: (r) =>
      vence(r) === hoy() ? (
        <Tag tone="aviso">{`Se cancela sola hoy a las ${textoHora(r.hour)}`}</Tag>
      ) : (
        fechaDia(vence(r))
      ),
  },
  {
    key: "cuando",
    header: "Cuándo",
    render: (r) => `${fechaDia(r.date)} | ${bloque(r)}`,
  },
  { key: "quien", header: "Unidad", render: quien },
  {
    key: "personas",
    header: "Personas",
    numeric: true,
    render: (r) => r.people,
  },
  { key: "motivo", header: "Motivo", render: (r) => r.note ?? "" },
];

const columnasCalendario: Column<Booking>[] = [
  { key: "cuando", header: "Hora", mobile: "title", render: bloque },
  {
    key: "estado",
    header: "Estado",
    mobile: "status",
    render: (r) => textoEstadoReserva[A_ESTADO[r.status]],
  },
  {
    key: "zona",
    header: "Zona",
    iconFor: (r) => iconoDeZona(claveZona(r.zone)),
    render: (r) => r.zone,
  },
  { key: "quien", header: "Unidad", render: quien },
  {
    key: "personas",
    header: "Personas",
    numeric: true,
    render: (r) => r.people,
  },
];

/** El servidor dice por qué no se pudo (409 o 404); si no respondió, el texto de siempre. */
const porque = (e: unknown) =>
  isApiError(e) && (e.status === 409 || e.status === 404) ? e.title : undefined;

/** A6 Reservas contra la API (E07 › CU-1.07.11 y .12): por aprobar y calendario del mes. */
export function ReservasApi() {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const activo = listo ? complexId : null;
  const [vista, setVista] = useState<Vista>("pendientes");
  const [zona, setZona] = useState("todas");
  const [mes, setMes] = useState(() => hoy().slice(0, 7));
  const [dia, setDia] = useState<string>(hoy);
  const pendientesQ = usePendingBookings(activo);
  const calendarioQ = useBookingCalendar(
    vista === "calendario" ? activo : null,
    mes,
    zona === "todas" ? null : zona,
  );
  const zonasQ = useAdminZones(activo);
  const decidir = useDecideBooking(activo);
  const refrescar = useRefreshBookings();
  const { saliendo, sacar, cancelar } = useSalida();

  const [cancelando, setCancelando] = useState<Booking | null>(null);
  const [errCancelar, setErrCancelar] = useState<string>();
  const [rechazando, setRechazando] = useState<Booking | null>(null);
  const [motivo, setMotivo] = useState<string | null>(null);
  const [errMotivo, setErrMotivo] = useState<string>();
  const [aviso, setAviso] = useState<{ msg: string; id: string } | null>(null);
  /** La acción falló: el diálogo sigue abierto y lo escrito se conserva. */
  const [falla, setFalla] = useState<{
    que: string;
    porque?: string;
    dialogo: boolean;
  } | null>(null);

  /** Aprobar o rechazar sacan la fila de «Por aprobar» con su salida; cancelar (calendario) cambia directo. */
  function resolver(
    r: Booking,
    d: BookingDecision,
    msg: string,
    que: string,
    dialogo: boolean,
    cerrar?: () => void,
  ) {
    decidir.mutate(d, {
      onSuccess: () => {
        setFalla(null);
        cerrar?.();
        if (d.kind === "approve" || d.kind === "reject") sacar(r.id, refrescar);
        else refrescar();
        setAviso({ msg, id: r.id });
      },
      onError: (e) => {
        setFalla({
          que: `${que} la reserva de ${r.unit}`,
          porque: porque(e),
          dialogo,
        });
        if (porque(e)) refrescar();
      },
    });
  }

  if (pendientesQ.isError && !pendientesQ.data)
    return (
      <Banner
        tone="error"
        action={
          <Button
            size="sm"
            variant="secondary"
            onClick={() => void pendientesQ.refetch()}
          >
            Reintentar
          </Button>
        }
      >
        No pudimos cargar las reservas.
      </Banner>
    );

  const visibles = calendarioQ.data ?? [];
  const marcas = visibles.reduce<Record<string, number>>(
    (m, r) => ({ ...m, [r.date]: (m[r.date] ?? 0) + 1 }),
    {},
  );
  const delDia = visibles
    .filter((r) => r.date === dia)
    .toSorted((a, b) => a.hour - b.hour);
  const deHoy = hoy();

  return (
    <>
      <Tabs
        label="Vista"
        options={[
          { value: "pendientes", label: "Por aprobar" },
          { value: "calendario", label: "Calendario" },
        ]}
        value={vista}
        onChange={(v) => {
          setVista(v as Vista);
          setFalla(null);
        }}
      >
        {falla &&
          !falla.dialogo &&
          (falla.porque ? (
            <Banner tone="error">{falla.porque}</Banner>
          ) : (
            <ErrorAccion que={falla.que} />
          ))}
        {vista === "pendientes" ? (
          <DataTable
            pageSize={20}
            caption="Reservas por aprobar"
            columns={columnasPendientes}
            rows={pendientesQ.data ?? []}
            rowKey={(r) => r.id}
            saliendo={saliendo}
            loading={!pendientesQ.data}
            actions={(r) => (
              <div className="flex flex-wrap gap-2">
                <Button
                  size="sm"
                  variant="secondary"
                  onClick={() =>
                    resolver(
                      r,
                      { id: r.id, kind: "approve" },
                      `Reserva de ${r.unit} aprobada. Le avisaremos al residente.`,
                      "aprobar",
                      false,
                    )
                  }
                >
                  Aprobar{" "}
                  <span className="sr-only">la reserva de {r.unit}</span>
                </Button>
                <Button
                  size="sm"
                  variant="ghost"
                  onClick={() => {
                    setMotivo(null);
                    setErrMotivo(undefined);
                    setFalla(null);
                    setRechazando(r);
                  }}
                >
                  Rechazar{" "}
                  <span className="sr-only">la reserva de {r.unit}</span>
                </Button>
              </div>
            )}
            empty={
              <EmptyState
                title="Nada por aprobar"
                description="Las reservas de zonas que requieren aprobación llegan aquí."
              />
            }
          />
        ) : (
          <div className="flex flex-col gap-6">
            <Combobox
              label="Zona"
              className="tablet:w-filter"
              value={zona}
              onChange={setZona}
              options={[
                { value: "todas", label: "Todas" },
                ...(zonasQ.data?.zones ?? []).map((z) => ({
                  value: z.id,
                  label: z.name,
                })),
              ]}
            />
            {calendarioQ.isError ? (
              <Banner
                tone="error"
                action={
                  <Button
                    size="sm"
                    variant="secondary"
                    onClick={() => void calendarioQ.refetch()}
                  >
                    Reintentar
                  </Button>
                }
              >
                No pudimos cargar el calendario.
              </Banner>
            ) : (
              <div className="flex flex-col gap-6 desktop:grid desktop:grid-cols-[minmax(24rem,2fr)_minmax(0,3fr)] desktop:items-start">
                <Calendario
                  mes={mes}
                  onMes={setMes}
                  dia={dia}
                  onDia={setDia}
                  marcas={marcas}
                  textoMarca={(n) => (n === 1 ? "1 reserva" : `${n} reservas`)}
                  desde={deHoy.slice(0, 7)}
                  hasta={sumarMes(deHoy.slice(0, 7), 5)}
                />
                <section
                  aria-labelledby="reservas-dia"
                  className="flex min-w-0 flex-col gap-4"
                >
                  <h3 id="reservas-dia" className="type-title-3">
                    {fechaDia(dia)}
                  </h3>
                  <DataTable
                    pageSize={20}
                    caption={`Reservas del ${fechaDia(dia)}`}
                    columns={columnasCalendario}
                    rows={delDia}
                    rowKey={(r) => r.id}
                    loading={!calendarioQ.data}
                    actions={(r) =>
                      r.date >= deHoy ? (
                        <Button
                          size="sm"
                          variant="ghost"
                          onClick={() => {
                            setErrCancelar(undefined);
                            setFalla(null);
                            setCancelando(r);
                          }}
                        >
                          Cancelar{" "}
                          <span className="sr-only">
                            la reserva de {r.unit}
                          </span>
                        </Button>
                      ) : null
                    }
                    empty={
                      <EmptyState
                        title="Ese día no hay reservas"
                        description="Los días con reservas muestran cuántas tienen."
                      />
                    }
                  />
                </section>
              </div>
            )}
          </div>
        )}

        <Dialog
          open={cancelando !== null}
          onOpenChange={(o) => {
            if (!o) setCancelando(null);
            setFalla(null);
          }}
          title={`¿Cancelar la reserva de ${cancelando?.unit ?? ""}?`}
          description={
            cancelando
              ? `${cancelando.zone}, ${fechaDia(cancelando.date)} | ${bloque(cancelando)}. El bloque queda libre y le enviamos el motivo al residente.`
              : undefined
          }
          footer={
            <>
              <Button
                variant="danger"
                loading={decidir.isPending}
                onClick={() => {
                  const el =
                    document.querySelector<HTMLTextAreaElement>(
                      "#motivo-cancelar",
                    );
                  const texto = el?.value.trim();
                  if (!texto) {
                    setErrCancelar("Escribe el motivo. Lo ve el residente.");
                    el?.focus();
                    return;
                  }
                  const r = cancelando!;
                  resolver(
                    r,
                    { id: r.id, kind: "cancel", reason: texto },
                    `Reserva de ${r.unit} cancelada. Le avisaremos al residente.`,
                    "cancelar",
                    true,
                    () => setCancelando(null),
                  );
                }}
              >
                Cancelar reserva
              </Button>
              <Button
                variant="ghost"
                onClick={() => {
                  setCancelando(null);
                  setFalla(null);
                }}
              >
                Mantenerla
              </Button>
            </>
          }
        >
          {falla?.dialogo &&
            cancelando &&
            (falla.porque ? (
              <Banner tone="error">{falla.porque}</Banner>
            ) : (
              <ErrorAccion que={falla.que} />
            ))}
          <TextArea
            id="motivo-cancelar"
            label="Motivo"
            rows={2}
            maxLength={300}
            error={errCancelar}
            required
            onChange={() => setErrCancelar(undefined)}
          />
        </Dialog>

        <Dialog
          open={rechazando !== null}
          onOpenChange={(o) => {
            if (!o) setRechazando(null);
            setFalla(null);
          }}
          title={`¿Rechazar la reserva de ${rechazando?.unit ?? ""}?`}
          description="El bloque queda libre y le enviamos el motivo al residente."
          footer={
            <>
              <Button
                variant="danger"
                loading={decidir.isPending}
                onClick={() => {
                  const el =
                    document.querySelector<HTMLTextAreaElement>("#otro-motivo");
                  const texto = motivo === "otro" ? el?.value.trim() : motivo;
                  if (!texto) {
                    setErrMotivo(
                      motivo === "otro"
                        ? "Escribe el motivo"
                        : "Elige el motivo",
                    );
                    (motivo === "otro"
                      ? el
                      : document.querySelector<HTMLInputElement>(
                          "input[name=motivo]",
                        )
                    )?.focus();
                    return;
                  }
                  const r = rechazando!;
                  resolver(
                    r,
                    { id: r.id, kind: "reject", reason: texto },
                    `Reserva de ${r.unit} rechazada. Le avisaremos al residente.`,
                    "rechazar",
                    true,
                    () => setRechazando(null),
                  );
                }}
              >
                Rechazar
              </Button>
              <Button
                variant="ghost"
                onClick={() => {
                  setRechazando(null);
                  setFalla(null);
                }}
              >
                Cancelar
              </Button>
            </>
          }
        >
          {falla?.dialogo &&
            rechazando &&
            (falla.porque ? (
              <Banner tone="error">{falla.porque}</Banner>
            ) : (
              <ErrorAccion que={falla.que} />
            ))}
          <fieldset
            className="flex flex-col"
            aria-describedby={errMotivo ? "motivo-error" : undefined}
          >
            <legend className="mb-2 type-label">Motivo</legend>
            {[...motivos, "otro"].map((m) => (
              <Radio
                key={m}
                name="motivo"
                value={m}
                label={m === "otro" ? "Otro" : m}
                checked={motivo === m}
                onChange={() => {
                  setMotivo(m);
                  setErrMotivo(undefined);
                }}
              />
            ))}
          </fieldset>
          {motivo === "otro" ? (
            <TextArea
              id="otro-motivo"
              label="Escribe el motivo"
              rows={2}
              maxLength={300}
              error={errMotivo}
            />
          ) : (
            <FieldNote id="motivo-error" error={errMotivo} />
          )}
        </Dialog>

        <UndoToast
          open={aviso !== null}
          message={aviso?.msg ?? ""}
          onClose={() => setAviso(null)}
          onUndo={() => {
            if (!aviso) return;
            cancelar();
            decidir.mutate(
              { id: aviso.id, kind: "undo" },
              {
                onSettled: refrescar,
                onError: (e) =>
                  setFalla({
                    que: "deshacer",
                    porque: porque(e),
                    dialogo: false,
                  }),
              },
            );
            setAviso(null);
          }}
        />
      </Tabs>
    </>
  );
}
