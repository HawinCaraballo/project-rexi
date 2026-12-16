"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { AHORA, conjunto, cuposOcupados, type DiaSemana, type Visita } from "@/data";
import { actualizarDemo, datosDemo, idDemo, useDemo } from "@/lib/demo/store";
import { hogarDe } from "../../hogar/hogar";
import { codigoCortoNuevo } from "../visitas";
import { horaCorta } from "@/lib/fechas";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox, Radio } from "@/components/ui/Choice";
import { Field, Select, FieldNote } from "@/components/ui/Field";
import { Panel } from "@/app/_wireframes/Shell";
import type { CreateVisitInput, VisitorRules } from "@/modules/visitors/types";
import type { ApiError } from "@/types/api";
import { USE_DEMO_DATA } from "@/lib/constants";
import { NuevoVisitanteApi } from "./NuevoVisitanteApi";

const dias = [
  { v: 1, n: "Lunes" },
  { v: 2, n: "Martes" },
  { v: 3, n: "Miércoles" },
  { v: 4, n: "Jueves" },
  { v: 5, n: "Viernes" },
  { v: 6, n: "Sábado" },
  { v: 0, n: "Domingo" },
];

type Campo = "nombre" | "documento" | "fecha" | "hora" | "dias" | "desde" | "hasta" | "fin" | "placa";
type Errores = Partial<Record<Campo, string>>;

/** Con API: la hora real de Bogotá, las reglas del conjunto y el guardado. `guardar` devuelve el id o el error. */
export interface ModoApi {
  hoy: string;
  ahoraHora: string;
  reglas: VisitorRules;
  guardar: (v: CreateVisitInput) => Promise<{ id: string } | ApiError>;
}

/** Campo de la API (FluentValidation) ↔ campo del formulario. */
const campoDe: Record<string, Campo> = {
  visitorname: "nombre",
  visitordocument: "documento",
  date: "fecha",
  time: "hora",
  days: "dias",
  from: "desde",
  to: "hasta",
  enddate: "fin",
  plate: "placa",
};

/** Hoy y la hora actual en Bogotá, según el reloj del prototipo. */
const HOY = AHORA.slice(0, 10);
const AHORA_HORA = horaCorta(AHORA);
const sumarDia = (dia: string) => {
  const d = new Date(`${dia}T12:00:00-05:00`);
  d.setDate(d.getDate() + 1);
  return d.toISOString().slice(0, 10);
};

/** Fecha ISO con la zona de Bogotá (-05:00), como los datos de ejemplo. */
const enBogota = (ms: number) => `${new Date(ms - 5 * 3600_000).toISOString().slice(0, 19)}-05:00`;

/** El residente de la demo (A-103) crea la visita y queda en el almacén, donde la ve portería. */
function crearVisita(d: FormData, tipo: "puntual" | "frecuente"): Visita {
  const t = (k: string) => String(d.get(k) ?? "").trim();
  const { yo, unidad } = hogarDe("vive");
  const id = idDemo("vis");
  const inicio = tipo === "puntual" ? `${t("fecha")}T${t("hora")}:00-05:00` : AHORA;
  const horas = Number(t("duracion") || 4);
  const placa = t("placa").replace(/[\s.-]/g, "").toUpperCase();
  return {
    id,
    conjuntoId: conjunto.id,
    unidadId: unidad,
    residenteId: yo.id,
    tipo,
    nombreVisitante: t("nombre"),
    documentoVisitante: t("documento") || undefined,
    placa: placa || undefined,
    codigoQR: `rexi:visita:${id}`,
    codigoCorto: codigoCortoNuevo(datosDemo().visitas),
    inicio,
    fin: tipo === "puntual" ? enBogota(new Date(inicio).getTime() + horas * 3600_000) : undefined,
    franja:
      tipo === "frecuente"
        ? { dias: d.getAll("dias").map((x) => Number(x) as DiaSemana), desde: t("desde"), hasta: t("hasta"), fechaFin: t("fin") || undefined }
        : undefined,
    cancelada: false,
  };
}

export function NuevoVisitante({ estado }: { estado: string }) {
  return USE_DEMO_DATA ? <FormularioVisitante estado={estado} /> : <NuevoVisitanteApi />;
}

/** El formulario del prototipo; con `api` guarda contra el backend. */
export function FormularioVisitante({ estado, api }: { estado: string; api?: ModoApi }) {
  const router = useRouter();
  const [tipo, setTipo] = useState<"puntual" | "frecuente">("puntual");
  const [vehiculo, setVehiculo] = useState(estado === "otro-dia" || estado === "sin-cupos");
  // Escenario «Cupos para otro día»: la visita es mañana (dato de ejemplo).
  const HOY_ = api?.hoy ?? HOY;
  const AHORA_HORA_ = api?.ahoraHora ?? AHORA_HORA;
  const [fecha, setFecha] = useState(estado === "otro-dia" ? sumarDia(HOY_) : HOY_);
  /** Con API: la creación falló; lo escrito se conserva. */
  const [fallo, setFallo] = useState(false);
  const [err, setErr] = useState<Errores>({});
  const [enviando, setEnviando] = useState(false);
  const reglas = api
    ? { exigirDocumentoVisitante: api.reglas.requireDocument, cupoParqueaderoVisitantes: api.reglas.parkingTotal, duracionMaximaVisitaHoras: api.reglas.maxHours }
    : conjunto.reglas;
  const exigeDocumento = reglas.exigirDocumentoVisitante || estado === "documento";
  const demo = useDemo();
  const libres = api ? api.reglas.parkingTotal - api.reglas.parkingUsed : estado === "sin-cupos" ? 0 : reglas.cupoParqueaderoVisitantes - cuposOcupados(demo.visitas);

  if (estado === "bloqueado") {
    const n = api?.reglas.overdueToBlock ?? 2;
    return (
      <Banner tone="warning" action={<ButtonLink href={api ? "/residente/mi-cuenta" : "/residente/mi-cuenta?unidad=A-303"} size="sm" variant="secondary">Ver mi cuenta</ButtonLink>}>
        Mientras tengas {n === 1 ? "1 cuota vencida" : `${n} cuotas vencidas`}, el conjunto no permite registrar visitantes. Cuando te pongas al día, o mientras tu comprobante esté en validación, puedes volver a hacerlo.
      </Banner>
    );
  }

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const next: Errores = {
      nombre: t("nombre") ? undefined : "Escribe el nombre del visitante",
      documento: exigeDocumento && !t("documento") ? "El conjunto pide el documento del visitante" : undefined,
      ...(tipo === "puntual"
        ? {
            fecha: !t("fecha") ? "Elige el día" : t("fecha") < HOY_ ? "Elige hoy o un día futuro" : undefined,
            hora: !t("hora") ? "Elige la hora de llegada" : t("fecha") === HOY_ && t("hora") < AHORA_HORA_ ? `Esa hora ya pasó. Ahora son las ${AHORA_HORA_}` : undefined,
          }
        : {
            dias: d.getAll("dias").length ? undefined : "Elige al menos un día",
            desde: t("desde") ? undefined : "Elige la hora de inicio",
            hasta: !t("hasta") ? "Elige la hora de fin" : t("hasta") === t("desde") ? "Debe ser distinta de la hora de inicio" : undefined,
            fin: t("fin") && t("fin") < HOY_ ? "Elige hoy o un día futuro" : undefined,
          }),
      placa: vehiculo && !t("placa") ? "Escribe la placa del vehículo" : undefined,
    };
    setErr(next);
    const primero = Object.entries(next).find(([, v]) => v)?.[0];
    if (primero) {
      (e.currentTarget.querySelector(`[name="${primero}"]`) as HTMLElement | null)?.focus();
      return;
    }
    setEnviando(true);
    if (api) {
      const form = e.currentTarget;
      const placa = t("placa").replace(/[\s.-]/g, "").toUpperCase();
      void api
        .guardar({
          kind: tipo === "puntual" ? "oneTime" : "frequent",
          visitorName: t("nombre"),
          visitorDocument: t("documento") || undefined,
          plate: vehiculo && placa ? placa : undefined,
          ...(tipo === "puntual"
            ? { date: t("fecha"), time: t("hora"), durationHours: Number(t("duracion") || 4) }
            : { days: d.getAll("dias").map(Number), from: t("desde"), to: t("hasta"), endDate: t("fin") || undefined }),
        })
        .then((r) => {
          if ("id" in r) return router.push(`/residente/visitantes/${r.id}?nuevo=1`);
          setEnviando(false);
          // 422: los errores van a su campo; cualquier otra falla deja lo escrito y ofrece «Reintentar».
          const porCampo: Errores = {};
          for (const [k, v] of Object.entries(r.errors ?? {})) {
            const c = campoDe[k.toLowerCase()];
            if (c && v[0]) porCampo[c] = v[0];
          }
          if (Object.keys(porCampo).length) {
            setErr(porCampo);
            (form.querySelector(`[name="${Object.keys(porCampo)[0]}"]`) as HTMLElement | null)?.focus();
          } else setFallo(true);
        });
      return;
    }
    const nueva = crearVisita(d, tipo);
    if (!vehiculo) nueva.placa = undefined;
    actualizarDemo((x) => ({ ...x, visitas: [nueva, ...x.visitas] }));
    router.push(`/residente/visitantes/${nueva.id}?nuevo=1`);
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {/* E9 (H04): con mora y el comprobante en validación, los bloqueos se suspenden. Informa, no bloquea. */}
      {estado === "validacion" && <Banner tone="info">Tu comprobante está en validación. Mientras tanto puedes registrar visitantes.</Banner>}
      {(estado === "error" || fallo) && <Banner tone="error">No pudimos crear el QR. Revisa tu conexión y vuelve a intentarlo; lo que escribiste sigue aquí.</Banner>}
      <Panel title="Visitante">
        <Field label="Nombre" name="nombre" autoComplete="off" error={err.nombre} required />
        {exigeDocumento && <Field label="Documento" name="documento" inputMode="numeric" error={err.documento} required />}
      </Panel>

      <Panel title="Cuándo viene">
        <fieldset className="flex flex-col gap-2">
          <legend className="sr-only">Tipo de visita</legend>
          <Radio name="tipo" label="Una vez" help="Familiar, amigo o técnico" checked={tipo === "puntual"} onChange={() => setTipo("puntual")} />
          <Radio name="tipo" label="Frecuente" help="Personal de servicio o familiar que viene seguido. Cada día dura máximo 24 horas." checked={tipo === "frecuente"} onChange={() => setTipo("frecuente")} />
        </fieldset>
        {tipo === "puntual" ? (
          <div className="grid gap-6 tablet:grid-cols-3">
            <Field label="Día" name="fecha" type="date" min={HOY_} value={fecha} onChange={(e) => setFecha(e.target.value)} error={err.fecha} required />
            <Field label="Hora de llegada" name="hora" type="time" defaultValue={AHORA_HORA_} error={err.hora} required />
            <Select label="Duración" name="duracion" defaultValue="4" help={`Máximo ${reglas.duracionMaximaVisitaHoras} horas`}>
              {[1, 2, 4, 8, 12, 24].filter((h) => h <= reglas.duracionMaximaVisitaHoras).map((h) => (
                <option key={h} value={h}>
                  {h === 1 ? "1 hora" : `${h} horas`}
                </option>
              ))}
            </Select>
          </div>
        ) : (
          <>
            <fieldset className="flex flex-col gap-2" aria-describedby={err.dias ? "dias-error" : undefined}>
              <legend className="mb-2 type-label">
                Días <span aria-hidden className="text-danger">*</span>
              </legend>
              <div className="grid grid-cols-2 gap-x-6 tablet:grid-cols-4">
                {dias.map((x) => (
                  <Checkbox key={x.v} name="dias" value={x.v} label={x.n} defaultChecked={x.v >= 1 && x.v <= 5} />
                ))}
              </div>
              <FieldNote id="dias-error" error={err.dias} />
            </fieldset>
            <div className="grid gap-6 tablet:grid-cols-3">
              <Field label="Desde" name="desde" type="time" defaultValue="07:00" error={err.desde} required />
              <Field label="Hasta" name="hasta" type="time" defaultValue="17:00" help="Si es antes del inicio, termina al otro día." error={err.hasta} required />
              <Field label="Hasta el día" name="fin" type="date" min={HOY_} help="Opcional" error={err.fin} />
            </div>
          </>
        )}
      </Panel>

      <Panel title="Vehículo">
        <Checkbox label="Viene en vehículo" checked={vehiculo} onChange={(e) => setVehiculo(e.target.checked)} />
        {vehiculo && (
          <>
            <Field label="Placa" name="placa" autoCapitalize="characters" autoComplete="off" error={err.placa} required />
            {/* F4 y B07: el cupo se ocupa al entrar. Para otro día no se puede saber; sin cupos hoy, entra a pie. */}
            {tipo === "puntual" && fecha !== HOY_ ? (
              <p className="type-body-sm text-text-secondary">Para otro día, el cupo se confirma al llegar. No se reserva.</p>
            ) : libres <= 0 ? (
              <Banner tone="warning">Ahora no hay cupos de visitantes. Si llega en vehículo, tu visita entra a pie.</Banner>
            ) : (
              <p className="type-body-sm text-text-secondary">
                Ahora hay {libres} de {reglas.cupoParqueaderoVisitantes} cupos de visitantes libres. El cupo se ocupa al entrar, no se reserva; si no hay cupo, tu visita entra a pie.
              </p>
            )}
          </>
        )}
      </Panel>

      <ActionBar>
        <Button type="submit" loading={enviando}>
          {estado === "error" || fallo ? "Reintentar" : "Crear QR"}
        </Button>
        <ButtonLink href="/residente/visitantes" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
