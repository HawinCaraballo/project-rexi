"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { CaretDown } from "@phosphor-icons/react";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox } from "@/components/ui/Choice";
import { Field, FieldNote, MoneyField, Select, controlClass } from "@/components/ui/Field";
import { Skeleton } from "@/components/ui/DataTable";
import { PageTitle, Panel } from "@/app/_wireframes/Shell";
import { fieldErrors } from "@/lib/apiErrors";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import {
  useAdminZone,
  useSaveZone,
} from "@/modules/bookings/hooks/useBookings";
import type { Zone, ZoneInput } from "@/modules/bookings/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { textoHora } from "../../../residente/reservas/datos";

const semana = [
  "Lunes",
  "Martes",
  "Miércoles",
  "Jueves",
  "Viernes",
  "Sábado",
  "Domingo",
];
/** Índice de getDay(): Lunes = 1 … Domingo = 0. */
const indice = (i: number) => (i + 1) % 7;
const horas = Array.from({ length: 19 }, (_, i) => i + 5);
const fila =
  "grid grid-cols-2 gap-x-4 tablet:grid-cols-[160px_var(--container-filter)_var(--container-filter)]";

type Horario = { abierto: boolean; abre: number; cierra: number };

/** Valores de partida de una zona nueva (*Supuesto*, los mismos de la demo). */
const NUEVA: ZoneInput = {
  name: "",
  capacity: 0,
  blockHours: 2,
  noticeDays: 1,
  cancelHours: 24,
  maxPerMonth: 2,
  requiresApproval: false,
  canonAmount: null,
  schedule: [0, 1, 2, 3, 4, 5, 6].map((day) => ({ day, opens: 8, closes: 20 })),
};

function Hora({
  label,
  name,
  value,
  onChange,
  error,
}: {
  label: string;
  name: string;
  value: number;
  onChange: (v: number) => void;
  error?: string;
}) {
  return (
    <div className="flex flex-col gap-2 tablet:max-w-filter">
      <div className="relative">
        <select
          aria-label={label}
          name={name}
          value={value}
          onChange={(e) => onChange(Number(e.target.value))}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? `${name}-note` : undefined}
          className={`${controlClass(error)} h-control-md appearance-none pr-10`}
        >
          {horas.map((x) => (
            <option key={x} value={x}>
              {textoHora(x)}
            </option>
          ))}
        </select>
        <CaretDown
          size={20}
          aria-hidden
          className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-text-secondary"
        />
      </div>
      <FieldNote id={`${name}-note`} error={error} />
    </div>
  );
}

/** A6 Agregar o editar zona contra la API (E07 › CU-1.07.13). <c>id</c> «nueva» crea una. */
export function EditarZonaApi({ id }: { id: string }) {
  const nueva = id === "nueva";
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const activo = listo ? complexId : null;
  const q = useAdminZone(activo, nueva ? null : id);

  if (!nueva && q.isError)
    return (
      <>
        <PageTitle title="Editar zona" />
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
          No pudimos cargar la zona.
        </Banner>
      </>
    );
  if (!nueva && !q.data)
    return (
      <>
        <PageTitle title="Editar zona" />
        <div aria-busy="true" className="flex flex-col gap-6">
          <span className="sr-only">Cargando la zona</span>
          <Skeleton className="h-40 w-full rounded-lg" />
          <Skeleton className="h-96 w-full rounded-lg" />
          <Skeleton className="h-40 w-full rounded-lg" />
        </div>
      </>
    );
  const zona = nueva ? NUEVA : q.data!;
  return (
    <>
      <PageTitle
        title={nueva ? "Agregar zona" : `Editar ${zona.name.toLowerCase()}`}
      />
      <Formulario
        key={nueva ? "nueva" : (q.data as Zone).id}
        zona={zona}
        id={nueva ? null : id}
        complexId={activo}
      />
    </>
  );
}

function Formulario({
  zona,
  id,
  complexId,
}: {
  zona: ZoneInput;
  id: string | null;
  complexId: string | null;
}) {
  const router = useRouter();
  const guardar = useSaveZone(complexId);
  const nueva = id === null;
  const [horarios, setHorarios] = useState<Horario[]>(() =>
    semana.map((_, i) => {
      const d = zona.schedule.find((x) => x.day === indice(i));
      return {
        abierto: Boolean(d),
        abre: d?.opens ?? 8,
        cierra: d?.closes ?? 20,
      };
    }),
  );
  const [bloque, setBloque] = useState(zona.blockHours);
  const [canon, setCanon] = useState(zona.canonAmount ? String(zona.canonAmount) : "");
  const [err, setErr] = useState<{
    nombre?: string;
    dias?: string;
    capacidad?: string;
    canon?: string;
    horario?: Record<number, string>;
  }>({});
  const [fallo, setFallo] = useState(false);

  const cambiar = (i: number, c: Partial<Horario>) =>
    setHorarios((l) => l.map((h, j) => (j === i ? { ...h, ...c } : h)));

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const malos: Record<number, string> = {};
    horarios.forEach((h, i) => {
      if (h.abierto && h.cierra - h.abre < bloque)
        malos[i] =
          `Debe caber al menos un bloque de ${bloque === 1 ? "1 hora" : `${bloque} horas`}`;
    });
    const next = {
      nombre: String(d.get("nombre") ?? "").trim()
        ? undefined
        : "Escribe el nombre",
      capacidad:
        Number(d.get("capacidad")) > 0
          ? undefined
          : "Escribe cuántas personas caben",
      dias: horarios.some((h) => h.abierto)
        ? undefined
        : "Abre al menos un día",
      horario: Object.keys(malos).length ? malos : undefined,
    };
    setErr(next);
    const primerHorario = Object.keys(malos)[0];
    const foco = next.nombre
      ? "nombre"
      : next.capacidad
        ? "capacidad"
        : next.dias
          ? "abierto-0"
          : primerHorario !== undefined
            ? `cierra-${primerHorario}`
            : null;
    if (foco) {
      (form.elements.namedItem(foco) as HTMLElement | null)?.focus();
      return;
    }
    const body: ZoneInput = {
      name: String(d.get("nombre")).trim(),
      capacity: Number(d.get("capacidad")),
      blockHours: bloque,
      noticeDays: Number(d.get("antelacion")),
      cancelHours: Number(d.get("cancelar")),
      maxPerMonth: Number(d.get("maximo")),
      requiresApproval: d.get("aprobacion") === "on",
      canonAmount: Number(canon) > 0 ? Number(canon) : null,
      schedule: horarios.flatMap((h, i) =>
        h.abierto ? [{ day: indice(i), opens: h.abre, closes: h.cierra }] : [],
      ),
    };
    guardar.mutate(
      { id, body },
      {
        onSuccess: () => router.push("/administradora/zonas?guardada=1"),
        onError: (error) => {
          const campos = fieldErrors(error, {
            name: "nombre",
            capacity: "capacidad",
            schedule: "dias",
            canonAmount: "canon",
          } as const);
          if (campos.nombre || campos.capacidad || campos.dias || campos.canon) setErr(campos);
          else setFallo(true);
        },
      },
    );
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {fallo && (
        <Banner tone="error">
          No pudimos guardar los cambios. Revisa la conexión y vuelve a
          intentarlo.
        </Banner>
      )}
      <Panel title="Zona">
        <Field
          label="Nombre"
          name="nombre"
          defaultValue={zona.name}
          help={nueva ? "Como «Salón social» o «Piscina»" : undefined}
          error={err.nombre}
          required
          className="tablet:max-w-reading"
        />
        <Field
          label="Capacidad"
          name="capacidad"
          type="number"
          inputMode="numeric"
          min={1}
          defaultValue={zona.capacity || undefined}
          help="Personas"
          error={err.capacidad}
          required
          className="tablet:max-w-filter"
        />
      </Panel>
      <Panel title="Horario">
        <Select
          label="Bloques de"
          name="bloque"
          value={bloque}
          onChange={(e) => setBloque(Number(e.target.value))}
          help="Cada reserva dura un bloque."
          className="tablet:max-w-filter"
        >
          {[1, 2, 3, 4, 6].map((h) => (
            <option key={h} value={h}>
              {h === 1 ? "1 hora" : `${h} horas`}
            </option>
          ))}
        </Select>
        <fieldset
          className="flex flex-col tablet:w-fit"
          aria-describedby={err.dias ? "dias-error" : undefined}
        >
          <legend className="mb-2 type-label">Días y horas</legend>
          <div
            aria-hidden
            className={`${fila} type-caption font-medium text-text-secondary`}
          >
            <span className="hidden tablet:block">Día</span>
            <span>Abre</span>
            <span>Cierra</span>
          </div>
          <ul className="flex flex-col divide-y-2 divide-divider">
            {semana.map((dia, i) => {
              const h = horarios[i];
              return (
                <li key={dia} className={`${fila} items-start gap-y-2 py-4`}>
                  <Checkbox
                    name={`abierto-${i}`}
                    label={dia}
                    checked={h.abierto}
                    onChange={(e) => cambiar(i, { abierto: e.target.checked })}
                    className="col-span-2 tablet:col-span-1"
                  />
                  {h.abierto ? (
                    <>
                      <Hora
                        label={`Abre el ${dia.toLowerCase()}`}
                        name={`abre-${i}`}
                        value={h.abre}
                        onChange={(v) => cambiar(i, { abre: v })}
                      />
                      <Hora
                        label={`Cierra el ${dia.toLowerCase()}`}
                        name={`cierra-${i}`}
                        value={h.cierra}
                        onChange={(v) => cambiar(i, { cierra: v })}
                        error={err.horario?.[i]}
                      />
                    </>
                  ) : (
                    <p className="col-span-2 type-body-sm text-text-tertiary tablet:flex tablet:min-h-target tablet:items-center">
                      Cerrado
                    </p>
                  )}
                </li>
              );
            })}
          </ul>
          <FieldNote id="dias-error" error={err.dias} />
        </fieldset>
      </Panel>
      <Panel title="Reglas">
        <div className="flex flex-col gap-6 tablet:flex-row tablet:flex-wrap tablet:items-start">
          <Select
            label="Antelación mínima"
            name="antelacion"
            defaultValue={zona.noticeDays}
            className="tablet:w-filter"
          >
            {[0, 1, 2, 3, 6, 8].map((n) => (
              <option key={n} value={n}>
                {n === 0 ? "El mismo día" : n === 1 ? "1 día" : `${n} días`}
              </option>
            ))}
          </Select>
          <Select
            label="Cancelar hasta"
            name="cancelar"
            defaultValue={zona.cancelHours}
            className="tablet:w-filter"
          >
            {[2, 12, 24, 48, 72].map((n) => (
              <option key={n} value={n}>
                {n} horas antes
              </option>
            ))}
          </Select>
          <Select
            label="Máximo por unidad al mes"
            name="maximo"
            defaultValue={zona.maxPerMonth}
            className="tablet:w-filter"
          >
            {[1, 2, 4, 8, 12].map((n) => (
              <option key={n} value={n}>
                {n === 1 ? "1 reserva" : `${n} reservas`}
              </option>
            ))}
          </Select>
        </div>
        <MoneyField
          label="Canon por reserva"
          name="canon"
          value={canon}
          onValueChange={setCanon}
          help="Opcional. Se cobra en la cuota de la unidad después de usar la zona. Déjalo vacío si no tiene costo."
          error={err.canon}
        />
        <Checkbox
          name="aprobacion"
          label="Requiere aprobación"
          defaultChecked={zona.requiresApproval}
          help="El bloque queda apartado hasta que apruebes. Si no respondes 24 horas antes, se cancela sola."
        />
      </Panel>
      <ActionBar
        note={
          nueva
            ? "Los residentes la ven al guardarla."
            : "Los cambios aplican a las reservas nuevas. Las ya hechas se mantienen."
        }
      >
        <Button type="submit" loading={guardar.isPending}>
          {fallo ? "Reintentar" : nueva ? "Agregar zona" : "Guardar cambios"}
        </Button>
        <ButtonLink href="/administradora/zonas" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
