"use client";

import { useEffect, useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tabs } from "@/components/ui/Tabs";
import { iconoDeZona } from "@/components/ui/iconos";
import { isApiError } from "@/lib/apiErrors";
import { formatCOP } from "@/lib/format";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import {
  useCancelBooking,
  useMyBookings,
} from "@/modules/bookings/hooks/useBookings";
import { A_ESTADO, claveZona, type Booking } from "@/modules/bookings/types";
import { SinAccesoRol } from "../rol";
import { CLAVE_RESERVA } from "./MisReservas";
import { fechaDia, sumarDiasISO, textoEstadoReserva, textoHora } from "./datos";

type Vista = "proximas" | "pasadas";
const POR_PAGINA = 20;
const hoy = () =>
  new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" });
const activa = (r: Booking) =>
  r.status === "confirmed" || r.status === "pending";
const cuando = (r: Booking) =>
  `${fechaDia(r.date)} | ${textoHora(r.hour)} a ${textoHora(r.endHour)}`;

/** Lo mismo que `queSigue` del prototipo: fecha límite de aprobación, plazo de cancelación o el motivo. */
function queSigue(r: Booking): string | undefined {
  if (r.status === "pending")
    return `El bloque queda apartado. Si la administración no responde antes del ${fechaDia(sumarDiasISO(r.date, -1))}, se cancela sola.`;
  if (r.status === "rejected" || r.status === "cancelled")
    return r.reason ?? undefined;
  if (r.date >= hoy() && !r.canCancel)
    return `Ya no se puede cancelar: el plazo era ${r.cancelHours} horas antes.`;
  return undefined;
}

const columnas: Column<Booking>[] = [
  {
    key: "zona",
    header: "Zona",
    mobile: "title",
    iconFor: (r) => iconoDeZona(claveZona(r.zone)),
    render: (r) => r.zone,
  },
  {
    key: "estado",
    header: "Estado",
    mobile: "status",
    render: (r) => textoEstadoReserva[A_ESTADO[r.status]],
  },
  { key: "cuando", header: "Cuándo", render: cuando },
  { key: "personas", header: "Personas", render: (r) => r.people },
  { key: "canon", header: "Canon", numeric: true, render: (r) => (r.fee > 0 ? formatCOP(r.fee) : "Sin canon") },
  { key: "sigue", header: "Qué sigue", render: queSigue },
];

/** C5 Mis reservas contra la API (E07 › CU-1.07.10). */
export function MisReservasApi({ hecha }: { hecha: boolean }) {
  const listo = useRequireSession();
  const q = useMyBookings(listo);
  const cancelar = useCancelBooking();
  const [vista, setVista] = useState<Vista>("proximas");
  const [pag, setPag] = useState(1);
  const [cancelando, setCancelando] = useState<Booking | null>(null);
  const [falloCancelar, setFalloCancelar] = useState<string | null>(null);
  const [aviso, setAviso] = useState<string | null>(null);

  useEffect(() => {
    if (!hecha) return;
    const dato = sessionStorage.getItem(CLAVE_RESERVA);
    if (!dato) return;
    const r = JSON.parse(dato) as { estado: string; zona: string; dia: string };
    // Se borra dentro del temporizador: en modo estricto el efecto corre dos veces y el primero se cancela.
    const t = setTimeout(() => {
      sessionStorage.removeItem(CLAVE_RESERVA);
      setAviso(
        r.estado === "pendiente"
          ? "Solicitud enviada. El bloque queda apartado y te avisamos cuando la administración responda."
          : `Reserva confirmada: ${r.zona}, ${fechaDia(r.dia)}.`,
      );
    }, 0);
    return () => clearTimeout(t);
  }, [hecha]);

  if (q.isError && isApiError(q.error) && q.error.status === 403)
    return (
      <SinAccesoRol titulo="Solo quien vive en la unidad reserva zonas comunes" />
    );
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
        No pudimos cargar tus reservas. Revisa tu conexión e intenta de nuevo.
      </Banner>
    );

  const d = hoy();
  const filas = (q.data ?? [])
    .filter((r) =>
      vista === "proximas"
        ? r.date >= d && activa(r)
        : r.date < d || !activa(r),
    )
    .toSorted((a, b) =>
      vista === "proximas"
        ? `${a.date}${a.hour}`.localeCompare(`${b.date}${b.hour}`)
        : b.date.localeCompare(a.date),
    );

  return (
    <>
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle
            size={24}
            aria-hidden
            className="shrink-0 text-secondary"
          />
          {aviso}
        </p>
      )}
      <Tabs
        label="Vista"
        options={[
          { value: "proximas", label: "Próximas" },
          { value: "pasadas", label: "Pasadas y canceladas" },
        ]}
        value={vista}
        onChange={(v) => {
          setVista(v as Vista);
          setPag(1);
        }}
      >
        <DataTable
          layout="cards"
          caption={
            vista === "proximas"
              ? "Mis próximas reservas"
              : "Mis reservas pasadas y canceladas"
          }
          columns={columnas}
          rows={pagina(filas, pag, POR_PAGINA)}
          rowKey={(r) => r.id}
          loading={!q.data}
          actions={(r) =>
            vista === "proximas" && r.canCancel ? (
              <Button
                size="sm"
                variant="ghost"
                onClick={() => {
                  setFalloCancelar(null);
                  setCancelando(r);
                }}
              >
                Cancelar <span className="sr-only">la reserva de {r.zone}</span>
              </Button>
            ) : null
          }
          empty={
            vista === "proximas" ? (
              <EmptyState
                title="No tienes reservas próximas"
                description="Con «Reservar» apartas el salón social, la zona BBQ o la cancha."
              />
            ) : (
              <EmptyState title="Aún no hay reservas pasadas" />
            )
          }
        />

        <Pagination
          page={pag}
          pageSize={POR_PAGINA}
          total={q.data ? filas.length : 0}
          onChange={setPag}
          label="Páginas de reservas"
        />

        <Dialog
          open={cancelando !== null}
          onOpenChange={(o) => !o && setCancelando(null)}
          title={`¿Cancelar la reserva de ${cancelando?.zone ?? ""}?`}
          description={
            cancelando
              ? `${cuando(cancelando)}. El bloque queda libre para otros.`
              : undefined
          }
          footer={
            <>
              <Button
                variant="danger"
                loading={cancelar.isPending}
                onClick={() =>
                  cancelar.mutate(cancelando!.id, {
                    onSuccess: () => {
                      setAviso("Reserva cancelada. El bloque quedó libre.");
                      setCancelando(null);
                    },
                    // 409: ya pasó el plazo o ya estaba cancelada; el servidor dice por qué.
                    onError: (e) =>
                      setFalloCancelar(
                        isApiError(e) && e.status === 409
                          ? e.title
                          : "No pudimos cancelar la reserva. Revisa tu conexión e intenta de nuevo.",
                      ),
                  })
                }
              >
                Cancelar reserva
              </Button>
              <Button variant="ghost" onClick={() => setCancelando(null)}>
                Mantenerla
              </Button>
            </>
          }
        >
          {falloCancelar && <Banner tone="error">{falloCancelar}</Banner>}
        </Dialog>
      </Tabs>
    </>
  );
}
