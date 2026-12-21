"use client";

import { useEffect, useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Field } from "@/components/ui/Field";
import { ErrorAccion } from "@/components/ui/Estados";
import { UndoToast } from "@/components/ui/UndoToast";
import { iconoDeZona } from "@/components/ui/iconos";
import { fieldErrors } from "@/lib/apiErrors";
import { formatCOP } from "@/lib/format";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import {
  useAdminZones,
  useCloseZone,
  useRemoveClosure,
} from "@/modules/bookings/hooks/useBookings";
import {
  AFFECTED_CODE,
  claveZona,
  type Closure,
  type Zone,
} from "@/modules/bookings/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import {
  fechaDia,
  textoCerrado,
  textoHora,
  type Zona,
} from "../../residente/reservas/datos";

const hoy = () =>
  new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" });

/** «10:00 a 22:00 | Cierra los Lunes»; si cada día tiene su horario, «Varía por día». */
function horario(z: Zone): string {
  const [primero] = z.schedule;
  const igual =
    primero &&
    z.schedule.every(
      (d) => d.opens === primero.opens && d.closes === primero.closes,
    );
  const cerrados = [0, 1, 2, 3, 4, 5, 6].filter(
    (d) => !z.schedule.some((x) => x.day === d),
  );
  return [
    igual
      ? `${textoHora(primero.opens)} a ${textoHora(primero.closes)}`
      : "Varía por día",
    textoCerrado({ cerradoDias: cerrados } as Zona),
  ]
    .filter(Boolean)
    .join(" | ");
}

const columnas: Column<Zone>[] = [
  {
    key: "nombre",
    header: "Zona",
    mobile: "title",
    iconFor: (z) => iconoDeZona(claveZona(z.name)),
    render: (z) => z.name,
  },
  {
    key: "aprobacion",
    header: "Reserva",
    render: (z) => (z.requiresApproval ? "Con aprobación" : "Al instante"),
  },
  { key: "horario", header: "Horario", render: horario },
  {
    key: "canon",
    header: "Canon",
    numeric: true,
    render: (z) => (z.canonAmount > 0 ? formatCOP(z.canonAmount) : "Sin canon"),
  },
  {
    key: "capacidad",
    header: "Capacidad",
    render: (z) => `${z.capacity} personas`,
  },
  {
    key: "reglas",
    header: "Reglas",
    render: (z) =>
      `${z.noticeDays === 0 ? "El mismo día" : `${z.noticeDays} ${z.noticeDays === 1 ? "día" : "días"} antes`} | Máximo ${z.maxPerMonth} al mes`,
  },
];

const textoFechas = (b: { from: string; to: string }) =>
  b.from === b.to
    ? fechaDia(b.from)
    : `${fechaDia(b.from)} al ${fechaDia(b.to)}`;

const columnasBloqueo: Column<Closure>[] = [
  {
    key: "zona",
    header: "Zona",
    mobile: "title",
    iconFor: (b) => iconoDeZona(claveZona(b.zone)),
    render: (b) => b.zone,
  },
  { key: "fechas", header: "Fechas", render: textoFechas },
  { key: "motivo", header: "Motivo", render: (b) => b.reason },
];

type Errores = { desde?: string; hasta?: string; motivo?: string };

/** A6 Zonas comunes contra la API (E07 › CU-1.07.13 y .14). */
export function ZonasApi({ guardada }: { guardada: boolean }) {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const activo = listo ? complexId : null;
  const q = useAdminZones(activo);
  const bloquearM = useCloseZone(activo);
  const quitarM = useRemoveClosure(activo);
  const [bloqueando, setBloqueando] = useState<Zone | null>(null);
  const [desde, setDesde] = useState("");
  const [err, setErr] = useState<Errores>({});
  const [afectadas, setAfectadas] = useState<number | null>(null);
  const [aviso, setAviso] = useState("");
  const [toast, setToast] = useState<{ msg: string; id: string } | null>(null);
  const [falla, setFalla] = useState<"bloquear" | "quitar" | null>(null);

  // En un efecto y no al iniciar el estado: Next conserva la página al volver de «Editar» y el estado viejo seguiría ahí.
  useEffect(() => {
    if (!guardada) return;
    const t = setTimeout(
      () => setAviso("Cambios guardados. Aplican a las reservas nuevas."),
      0,
    );
    return () => clearTimeout(t);
  }, [guardada]);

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
        No pudimos cargar las zonas comunes.
      </Banner>
    );

  function bloquear(form: HTMLFormElement) {
    const d = new FormData(form);
    const hasta = String(d.get("hasta") ?? "") || desde;
    const motivo = String(d.get("motivo") ?? "").trim();
    const next: Errores = {
      desde: !desde
        ? "Elige la fecha"
        : desde < hoy()
          ? "Elige hoy o una fecha futura"
          : undefined,
      hasta:
        desde && hasta < desde
          ? "Debe ser igual o después de «Desde»"
          : undefined,
      motivo: motivo ? undefined : "Escribe el motivo. Lo ven los residentes",
    };
    setErr(next);
    const primero = (["desde", "hasta", "motivo"] as const).find(
      (k) => next[k],
    );
    if (primero) {
      (form.elements.namedItem(primero) as HTMLElement).focus();
      return;
    }
    const zona = bloqueando!;
    bloquearM.mutate(
      // La primera vez sin confirmar: si hay reservas en esas fechas, el servidor dice cuántas y se pide confirmar.
      {
        zoneId: zona.id,
        body: {
          from: desde,
          to: hasta,
          reason: motivo,
          confirm: afectadas !== null,
        },
      },
      {
        onSuccess: (r) => {
          setFalla(null);
          const n = r.cancelled;
          setAviso(
            `${zona.name} bloqueada: ${textoFechas(r.closure)}.${n ? ` Cancelamos ${n === 1 ? "1 reserva" : `${n} reservas`} y les avisamos con el motivo.` : ""}`,
          );
          setBloqueando(null);
        },
        onError: (e) => {
          const p = e as { code?: string; affected?: number };
          if (p.code === AFFECTED_CODE && typeof p.affected === "number")
            return setAfectadas(p.affected);
          const campos = fieldErrors(e, {
            from: "desde",
            to: "hasta",
            reason: "motivo",
          } as const);
          if (campos.desde || campos.hasta || campos.motivo) setErr(campos);
          else setFalla("bloquear");
        },
      },
    );
  }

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
      <DataTable
        caption="Zonas comunes"
        columns={columnas}
        rows={q.data?.zones ?? []}
        rowKey={(z) => z.id}
        loading={!q.data}
        rowHref={(z) => `/administradora/zonas/editar?id=${z.id}`}
        actions={(z) => (
          <div className="flex flex-wrap gap-2">
            <ButtonLink
              href={`/administradora/zonas/editar?id=${z.id}`}
              size="sm"
              variant="ghost"
            >
              Editar <span className="sr-only">{z.name}</span>
            </ButtonLink>
            <Button
              size="sm"
              variant="ghost"
              onClick={() => {
                setErr({});
                setDesde("");
                setAfectadas(null);
                setFalla(null);
                setBloqueando(z);
              }}
            >
              Bloquear fechas <span className="sr-only">de {z.name}</span>
            </Button>
          </div>
        )}
        empty={
          <EmptyState
            title="Aún no hay zonas comunes"
            description="Con «Agregar zona» creas las que se reservan, como el salón social o la zona BBQ."
          />
        }
      />

      {(q.data?.zones.length ?? 1) > 0 && (
        <section aria-labelledby="bloqueos" className="flex flex-col gap-4">
          <h2 id="bloqueos" className="type-title-3">
            Fechas bloqueadas
          </h2>
          {falla === "quitar" && <ErrorAccion que="quitar el bloqueo" />}
          <DataTable
            caption="Fechas bloqueadas"
            columns={columnasBloqueo}
            rows={q.data?.closures ?? []}
            rowKey={(b) => b.id}
            loading={!q.data}
            actions={(b) => (
              <Button
                size="sm"
                variant="ghost"
                onClick={() =>
                  quitarM.mutate(
                    { id: b.id, restore: false },
                    {
                      onSuccess: () => {
                        setFalla(null);
                        setToast({
                          msg: `Bloqueo quitado. ${b.zone} se puede reservar ese día`,
                          id: b.id,
                        });
                      },
                      onError: () => setFalla("quitar"),
                    },
                  )
                }
              >
                Quitar{" "}
                <span className="sr-only">el bloqueo del {textoFechas(b)}</span>
              </Button>
            )}
            empty={<EmptyState title="No hay fechas bloqueadas" />}
          />
        </section>
      )}

      <Dialog
        open={bloqueando !== null}
        onOpenChange={(o) => {
          if (!o) setBloqueando(null);
          setFalla(null);
        }}
        title={`Bloquear fechas de ${bloqueando?.name ?? ""}`}
        description="Por mantenimiento o un evento del conjunto. Nadie puede reservar esos días."
        footer={
          <>
            <Button
              type="submit"
              form="bloquear"
              variant={afectadas ? "danger" : "primary"}
              loading={bloquearM.isPending}
            >
              {afectadas
                ? `Bloquear y cancelar ${afectadas === 1 ? "1 reserva" : `${afectadas} reservas`}`
                : "Bloquear"}
            </Button>
            <Button
              variant="ghost"
              onClick={() => {
                setBloqueando(null);
                setFalla(null);
              }}
            >
              Cancelar
            </Button>
          </>
        }
      >
        <form
          id="bloquear"
          noValidate
          className="flex flex-col gap-6"
          onSubmit={(e) => {
            e.preventDefault();
            bloquear(e.currentTarget);
          }}
          onChange={() => setAfectadas(null)}
        >
          {falla === "bloquear" && <ErrorAccion que="bloquear las fechas" />}
          <div className="grid gap-6 tablet:grid-cols-2">
            <Field
              label="Desde"
              name="desde"
              type="date"
              min={hoy()}
              value={desde}
              onChange={(e) => setDesde(e.target.value)}
              error={err.desde}
              required
            />
            <Field
              label="Hasta"
              name="hasta"
              type="date"
              min={desde || hoy()}
              help="Vacío si es un solo día"
              error={err.hasta}
            />
          </div>
          <Field
            label="Motivo"
            name="motivo"
            help="Como «Pintura del salón»"
            error={err.motivo}
            required
          />
          {afectadas !== null && (
            <Banner tone="warning">
              Hay {afectadas === 1 ? "1 reserva" : `${afectadas} reservas`} en
              esas fechas. Se cancelan y les avisamos a los residentes con el
              motivo.
            </Banner>
          )}
        </form>
      </Dialog>

      <UndoToast
        open={toast !== null}
        message={toast?.msg ?? ""}
        onClose={() => setToast(null)}
        onUndo={() => {
          if (toast)
            quitarM.mutate(
              { id: toast.id, restore: true },
              { onError: () => setFalla("quitar") },
            );
          setToast(null);
        }}
      />
    </>
  );
}
