"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { iconoDeZona } from "@/components/ui/iconos";
import { Field, FieldNote, TextArea } from "@/components/ui/Field";
import { ChoiceTile } from "@/components/ui/ChoiceTile";
import { Skeleton } from "@/components/ui/DataTable";
import { ErrorAccion } from "@/components/ui/Estados";
import { Datum, Panel } from "@/app/_wireframes/Shell";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { formatCOP } from "@/lib/format";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import {
  useCreateBooking,
  useMyBookingZones,
  useZoneAvailability,
} from "@/modules/bookings/hooks/useBookings";
import {
  ARREARS_CODE,
  claveZona,
  type BookingRule,
  type DayAvailability,
  type Zone,
} from "@/modules/bookings/types";
import { SinAccesoRol } from "../../rol";
import { CLAVE_RESERVA } from "../MisReservas";
import { fechaDia, nombreDia, textoHora } from "../datos";

const MESES = [
  "Enero",
  "Febrero",
  "Marzo",
  "Abril",
  "Mayo",
  "Junio",
  "Julio",
  "Agosto",
  "Septiembre",
  "Octubre",
  "Noviembre",
  "Diciembre",
];
const textoBloque = (h: number, fin: number) =>
  `${textoHora(h)} a ${textoHora(fin)}`;

/** Las mismas palabras que `reglaIncumplida` del prototipo. */
function textoRegla(r: BookingRule): string {
  if (r.kind === "maxPerMonth")
    return `Tu unidad ya tiene ${r.used === 1 ? "1 reserva" : `${r.used} reservas`} de esta zona en ${MESES[r.month - 1]}. El máximo es ${r.max}.`;
  return `Esta zona se reserva con ${r.noticeDays === 1 ? "1 día" : `${r.noticeDays} días`} de antelación. Prueba desde el ${fechaDia(r.from)}.`;
}

/** Siguiente bloque libre que cumple las reglas, desde el día elegido. */
function sugerencia(
  dias: DayAvailability[],
  desde: string,
): { dia: string; hora: number; fin: number } | undefined {
  for (const d of dias.filter((x) => x.date >= desde && !x.rule)) {
    const b = d.blocks.find((x) => x.state === "free");
    if (b) return { dia: d.date, hora: b.hour, fin: b.endHour };
  }
  return undefined;
}

const codigo = (e: unknown) => (e as { code?: string } | undefined)?.code;

/**
 * C5 Reservar zona común contra la API (E07 › CU-1.07.08 y .09). El calendario, los bloques y las reglas los decide
 * el backend; la pantalla solo los muestra. Si otra unidad toma el bloque al mismo tiempo, gana la primera.
 */
export function NuevaReservaApi() {
  const router = useRouter();
  const listo = useRequireSession();
  const zonasQ = useMyBookingZones(listo);
  const [zonaId, setZonaId] = useState<string | null>(null);
  const disp = useZoneAvailability(zonaId);
  const crear = useCreateBooking();
  const [fallo, setFallo] = useState(false);
  const [dia, setDia] = useState<string | null>(null);
  const [hora, setHora] = useState<number | null>(null);
  const [err, setErr] = useState<{
    zona?: string;
    bloque?: string;
    personas?: string;
  }>({});
  const [conflicto, setConflicto] = useState(false);

  if (zonasQ.isError && isApiError(zonasQ.error) && zonasQ.error.status === 403)
    return (
      <SinAccesoRol titulo="Solo quien vive en la unidad reserva zonas comunes" />
    );
  if (zonasQ.isError)
    return (
      <Banner
        tone="error"
        action={
          <Button
            size="sm"
            variant="secondary"
            onClick={() => void zonasQ.refetch()}
          >
            Reintentar
          </Button>
        }
      >
        No pudimos cargar las zonas comunes. Revisa tu conexión e intenta de
        nuevo.
      </Banner>
    );
  if (!zonasQ.data)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-40 w-full rounded-lg" />
      </div>
    );

  const { zones, blockedByArrears, arrearsSuspended } = zonasQ.data;
  if (blockedByArrears)
    return (
      <Banner
        tone="warning"
        action={
          <ButtonLink href="/residente/mi-cuenta" size="sm" variant="secondary">
            Ver mi cuenta
          </ButtonLink>
        }
      >
        Tu unidad tiene cuotas vencidas y el conjunto bloquea las reservas
        nuevas por mora. Al ponerte al día puedes reservar otra vez. Tus
        reservas ya confirmadas se mantienen.
      </Banner>
    );

  const z: Zone | undefined = zones.find((x) => x.id === zonaId);
  const dias = disp.data?.zoneId === zonaId ? (disp.data?.days ?? []) : [];
  const elegido = dias.find((d) => d.date === dia);
  const regla = elegido?.rule ? textoRegla(elegido.rule) : undefined;
  const sug = z && dia ? sugerencia(dias, dia) : undefined;

  function elegirZona(id: string) {
    setZonaId(id);
    setDia(null);
    setHora(null);
    setConflicto(false);
    setErr({});
  }

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const personas = Number(d.get("personas"));
    const next = {
      zona: z ? undefined : "Elige la zona",
      bloque: !z
        ? undefined
        : !dia || hora === null
          ? "Elige el día y la hora"
          : regla
            ? "Elige otro día"
            : undefined,
      personas: !z
        ? undefined
        : !personas || personas < 1
          ? "Escribe cuántas personas van"
          : personas > z.capacity
            ? `Caben hasta ${z.capacity} personas`
            : undefined,
    };
    setErr(next);
    const primero = (["zona", "bloque", "personas"] as const).find(
      (k) => next[k],
    );
    if (primero) {
      const el =
        primero === "personas"
          ? (form.elements.namedItem("personas") as HTMLElement)
          : document
              .getElementById(`${primero}-grupo`)
              ?.querySelector<HTMLElement>("input:not([disabled])");
      el?.focus();
      return;
    }
    const nota = String(d.get("nota") ?? "").trim();
    crear.mutate(
      {
        zoneId: z!.id,
        date: dia!,
        hour: hora!,
        people: personas,
        ...(nota && { note: nota }),
      },
      {
        onSuccess: (r) => {
          setFallo(false);
          sessionStorage.setItem(
            CLAVE_RESERVA,
            JSON.stringify({
              estado: r.status === "pending" ? "pendiente" : "confirmada",
              zona: r.zone,
              dia: r.date,
            }),
          );
          router.push("/residente/reservas?hecha=1");
        },
        onError: (error) => {
          if (codigo(error) === ARREARS_CODE) return void zonasQ.refetch();
          if (isApiError(error) && error.status === 409) {
            // Otra unidad tomó el bloque: se actualiza el calendario y se sugiere el libre más cercano.
            setConflicto(true);
            setHora(null);
            void disp.refetch();
            return;
          }
          const campos = fieldErrors(error, {
            zoneId: "zona",
            date: "bloque",
            hour: "bloque",
            people: "personas",
          } as const);
          if (campos.zona || campos.bloque || campos.personas) {
            setErr(campos);
            void disp.refetch();
          } else setFallo(true);
        },
      },
    );
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {/* E9 (H04): con mora y el comprobante en validación, los bloqueos se suspenden. Informa, no bloquea. */}
      {arrearsSuspended && (
        <Banner tone="info">
          Tu comprobante está en validación. Mientras tanto puedes reservar.
        </Banner>
      )}
      <Panel title="Zona">
        {zones.length === 0 ? (
          <p className="type-body text-text-secondary">
            Tu conjunto aún no tiene zonas para reservar.
          </p>
        ) : (
          <fieldset
            id="zona-grupo"
            className="grid grid-cols-1 gap-2 tablet:grid-cols-3"
            aria-describedby={err.zona ? "zona-error" : undefined}
          >
            <legend className="sr-only">Zona</legend>
            {zones.map((x) => (
              <ChoiceTile
                icon={iconoDeZona(claveZona(x.name))}
                key={x.id}
                name="zona"
                value={x.id}
                checked={zonaId === x.id}
                onChange={() => elegirZona(x.id)}
                label={x.name}
                help={`Hasta ${x.capacity} personas, ${x.requiresApproval ? "la aprueba la administración" : "se confirma al instante"}${x.canonAmount > 0 ? ` | Canon ${formatCOP(x.canonAmount)}` : ""}`}
              />
            ))}
          </fieldset>
        )}
        <FieldNote id="zona-error" error={err.zona} />
        {z && (
          <dl className="grid grid-cols-2 gap-4 border-t-2 border-divider pt-4 tablet:grid-cols-4">
            <Datum label="Antelación" numeric>
              {z.noticeDays === 0
                ? "El mismo día"
                : z.noticeDays === 1
                  ? "1 día"
                  : `${z.noticeDays} días`}
            </Datum>
            <Datum label="Cancelar hasta" numeric>
              {z.cancelHours} horas antes
            </Datum>
            <Datum label="Máximo al mes" numeric>
              {z.maxPerMonth === 1 ? "1 reserva" : `${z.maxPerMonth} reservas`}
            </Datum>
            <Datum label="Bloques de" numeric>
              {z.blockHours === 1 ? "1 hora" : `${z.blockHours} horas`}
            </Datum>
          </dl>
        )}
      </Panel>

      {z && (
        <Panel title="Día y hora">
          {disp.isError ? (
            <Banner
              tone="error"
              action={
                <Button
                  size="sm"
                  variant="secondary"
                  onClick={() => void disp.refetch()}
                >
                  Reintentar
                </Button>
              }
            >
              No pudimos cargar el calendario. Revisa tu conexión e intenta de
              nuevo.
            </Banner>
          ) : !dias.length ? (
            <div
              aria-busy="true"
              className="grid grid-cols-4 gap-2 tablet:grid-cols-7"
            >
              <span className="sr-only">Cargando el calendario</span>
              {Array.from({ length: 14 }, (_, i) => (
                <Skeleton key={i} className="h-16 rounded-md" />
              ))}
            </div>
          ) : (
            <div
              id="bloque-grupo"
              className="flex flex-col gap-4"
              aria-describedby={err.bloque ? "bloque-error" : undefined}
            >
              <fieldset className="flex flex-col gap-2">
                <legend className="mb-2 type-label">Día</legend>
                <div className="grid grid-cols-4 gap-2 tablet:grid-cols-7">
                  {dias.map((d) => {
                    const cerrado = d.blocks.every(
                      (b) => b.state === "unavailable",
                    );
                    return (
                      <ChoiceTile
                        key={d.date}
                        name="dia"
                        value={d.date}
                        checked={dia === d.date}
                        disabled={cerrado}
                        onChange={() => {
                          setDia(d.date);
                          setHora(null);
                          setConflicto(false);
                          setErr((x) => ({ ...x, bloque: undefined }));
                        }}
                        label={`${fechaDia(d.date)}${cerrado ? ", cerrado" : ""}`}
                      >
                        <span className="type-caption">
                          {nombreDia(d.date)}
                        </span>
                        <span className="tabular-nums">
                          {Number(d.date.slice(8))}
                        </span>
                      </ChoiceTile>
                    );
                  })}
                </div>
              </fieldset>

              {dia && regla && (
                <Banner
                  tone="warning"
                  action={
                    sug ? (
                      <Button
                        size="sm"
                        variant="secondary"
                        onClick={() => {
                          setDia(sug.dia);
                          setHora(sug.hora);
                        }}
                      >
                        Usar {nombreDia(sug.dia)} {Number(sug.dia.slice(8))}
                      </Button>
                    ) : undefined
                  }
                >
                  {regla}
                </Banner>
              )}

              {conflicto && (
                <Banner
                  tone="warning"
                  action={
                    sug ? (
                      <Button
                        size="sm"
                        variant="secondary"
                        onClick={() => {
                          setDia(sug.dia);
                          setHora(sug.hora);
                          setConflicto(false);
                        }}
                      >
                        Usar ese
                      </Button>
                    ) : undefined
                  }
                >
                  Alguien reservó ese bloque justo antes que tú. Elige otro
                  {sug
                    ? `: el más cercano libre es ${fechaDia(sug.dia)}, ${textoBloque(sug.hora, sug.fin)}`
                    : ""}
                  .
                </Banner>
              )}

              {elegido && !regla && (
                <fieldset className="flex flex-col gap-2">
                  <legend className="mb-2 type-label">
                    Hora, {fechaDia(elegido.date)}
                  </legend>
                  <div className="grid grid-cols-2 gap-2 tablet:grid-cols-4">
                    {elegido.blocks.map((b) => (
                      <ChoiceTile
                        key={b.hour}
                        name="hora"
                        value={String(b.hour)}
                        checked={hora === b.hour}
                        disabled={b.state !== "free"}
                        onChange={() => {
                          setHora(b.hour);
                          setConflicto(false);
                          setErr((x) => ({ ...x, bloque: undefined }));
                        }}
                        label={`${textoBloque(b.hour, b.endHour)}${b.state === "taken" ? ", ocupado" : b.state === "unavailable" ? ", no disponible" : ""}`}
                      >
                        <span className="tabular-nums">
                          {textoBloque(b.hour, b.endHour)}
                        </span>
                        {b.state !== "free" && (
                          <span className="type-caption">
                            {b.state === "taken" ? "Ocupado" : "No disponible"}
                          </span>
                        )}
                      </ChoiceTile>
                    ))}
                  </div>
                </fieldset>
              )}
            </div>
          )}
          <FieldNote id="bloque-error" error={err.bloque} />
        </Panel>
      )}

      {z && (
        <Panel title="Detalles">
          <Field
            label="Personas"
            name="personas"
            type="number"
            inputMode="numeric"
            min={1}
            max={z.capacity}
            help={`Hasta ${z.capacity}`}
            error={err.personas}
            required
            className="tablet:max-w-filter"
          />
          <TextArea
            label="Nota para la administración"
            name="nota"
            help="Opcional"
            rows={2}
          />
        </Panel>
      )}

      {fallo && <ErrorAccion que="guardar la reserva" />}
      <ActionBar
        note={
          !z
            ? undefined
            : z.requiresApproval
              ? z.canonAmount > 0
              ? `Canon de ${formatCOP(z.canonAmount)}: se cobra en tu cuota después de usar la zona. El bloque queda apartado mientras la administración la aprueba.`
              : "El bloque queda apartado mientras la administración la aprueba."
              : z.canonAmount > 0
                ? `Canon de ${formatCOP(z.canonAmount)}: se cobra en tu cuota después de usar la zona. Se confirma al instante.`
                : "Sin costo. Se confirma al instante."
        }
      >
        <Button type="submit" loading={crear.isPending}>
          {fallo
            ? "Reintentar"
            : z?.requiresApproval
              ? "Solicitar reserva"
              : "Reservar"}
        </Button>
        <ButtonLink href="/residente/reservas" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
