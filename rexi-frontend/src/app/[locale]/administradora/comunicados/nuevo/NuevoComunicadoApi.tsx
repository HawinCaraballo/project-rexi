"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { X } from "@phosphor-icons/react";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox, Radio } from "@/components/ui/Choice";
import { Combobox } from "@/components/ui/Combobox";
import { Field, FieldNote, Select, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Skeleton } from "@/components/ui/DataTable";
import { NoExiste } from "@/components/ui/Estados";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import {
  useAnnouncement,
  useReach,
  useSaveAnnouncement,
} from "@/modules/announcements/hooks/useAnnouncements";
import type {
  AnnouncementDetail,
  Audience,
  AudienceKind,
  AudienceRole,
} from "@/modules/announcements/types";
import {
  useActiveComplexId,
  useStructure,
} from "@/modules/residential/hooks/useResidential";
import { useResidentUnits } from "@/modules/residential/hooks/useResidents";
import { Panel } from "@/app/_wireframes/Shell";

const horas = Array.from({ length: 15 }, (_, i) => i + 6);
const textoHora = (h: number) => `${String(h).padStart(2, "0")}:00`;
const ahoraBogota = () => {
  const p = new Intl.DateTimeFormat("en-CA", {
    timeZone: "America/Bogota",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    hourCycle: "h23",
  })
    .formatToParts(new Date())
    .reduce<Record<string, string>>(
      (o, x) => ({ ...o, [x.type]: x.value }),
      {},
    );
  return { dia: `${p.year}-${p.month}-${p.day}`, hora: Number(p.hour) };
};
/** Día y hora de Bogotá de una fecha ISO de la API. */
const enBogota = (iso: string) => {
  const d = new Date(iso);
  return {
    dia: d.toLocaleDateString("en-CA", { timeZone: "America/Bogota" }),
    hora: Number(
      new Intl.DateTimeFormat("en-CA", {
        timeZone: "America/Bogota",
        hour: "2-digit",
        hourCycle: "h23",
      }).format(d),
    ),
  };
};

/** *Supuesto*: el adjunto es PDF, JPG o PNG de hasta 10 MB. Los límites los confirma ingeniería. */
const TIPOS_ADJUNTO = ["application/pdf", "image/jpeg", "image/png"];
const MAX_ADJUNTO = 10 * 1024 * 1024;
const ERROR_ADJUNTO =
  "Ese archivo no sirve. Sube un PDF, JPG o PNG de hasta 10 MB";

type Campo = "titulo" | "texto" | "adjunto" | "audiencia" | "hasta" | "dia";
const CAMPOS_API: Record<string, Campo> = {
  title: "titulo",
  body: "texto",
  attachment: "adjunto",
  audience: "audiencia",
  importantUntil: "hasta",
  publishAt: "dia",
};

/** A6 Nuevo comunicado y Editar, con la API (CU-1.08.01 y .02). */
export function NuevoComunicadoApi({ id }: { id: string | null }) {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const q = useAnnouncement(listo ? complexId : null, id);

  if (id && q.isError && !q.data) {
    if (isApiError(q.error) && q.error.status === 404)
      return (
        <NoExiste
          titulo="Este comunicado no existe"
          descripcion="El enlace es viejo o el comunicado se canceló."
          volver="/administradora/comunicados"
          etiqueta="Ver comunicados"
        />
      );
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
        No pudimos cargar el comunicado.
      </Banner>
    );
  }
  if ((id && !q.data) || !complexId)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando el comunicado</span>
        <Skeleton className="h-96 w-full rounded-lg" />
        <Skeleton className="h-40 w-full rounded-lg" />
      </div>
    );
  return <Formulario key={id ?? "nuevo"} complexId={complexId} base={q.data} />;
}

function Formulario({
  complexId,
  base,
}: {
  complexId: string;
  base?: AnnouncementDetail;
}) {
  const router = useRouter();
  const torres = useStructure(complexId, undefined, 1, 1).data?.towers ?? [];
  const unidades = useResidentUnits(complexId).data ?? [];
  const guardarM = useSaveAnnouncement(complexId);
  const a = base?.audienceValue;
  const [tipo, setTipo] = useState<AudienceKind>(a?.kind ?? "complex");
  const [misTorres, setMisTorres] = useState<string[]>(
    a?.kind === "towers" ? a.towerIds : [],
  );
  const [misUnidades, setMisUnidades] = useState<string[]>(
    a?.kind === "units" ? a.unitIds : [],
  );
  const [rol, setRol] = useState<AudienceRole>(a?.role ?? "all");
  const [importante, setImportante] = useState(Boolean(base?.importantUntil));
  const [cuando, setCuando] = useState<"ahora" | "programar">(
    base?.status === "scheduled" ? "programar" : "ahora",
  );
  const [archivo, setArchivo] = useState<File | null>(null);
  const [err, setErr] = useState<Partial<Record<Campo, string>>>({});
  const [errAdjunto, setErrAdjunto] = useState<string | undefined>();
  /** Falla al guardar: con 409 o 404 lo que dice el servidor; si no, el error genérico. */
  const [fallo, setFallo] = useState<string | true | null>(null);

  const audiencia: Audience = {
    kind: tipo,
    towerIds: tipo === "towers" ? misTorres : [],
    unitIds: tipo === "units" ? misUnidades : [],
    role: rol,
  };
  const eligio =
    tipo === "complex" ||
    (tipo === "towers" ? misTorres.length > 0 : misUnidades.length > 0);
  const alcance = useReach(complexId, eligio ? audiencia : null).data;
  const editando = Boolean(base);
  const publicado = base?.status === "published";
  const etiqueta = (u: string) => unidades.find((x) => x.id === u)?.label ?? "";
  const inicio = base?.status === "scheduled" ? enBogota(base.date) : null;

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const { dia: HOY, hora: HORA } = ahoraBogota();
    const next: Partial<Record<Campo, string>> = {
      titulo: t("titulo") ? undefined : "Escribe el título",
      adjunto: errAdjunto,
      texto: t("texto") ? undefined : "Escribe el comunicado",
      audiencia: !eligio
        ? tipo === "towers"
          ? "Elige al menos una torre"
          : "Agrega al menos una unidad"
        : alcance?.recipients === 0
          ? "Nadie lo va a recibir. Cambia la audiencia."
          : undefined,
      hasta: !importante
        ? undefined
        : !t("hasta")
          ? "Elige hasta cuándo queda fijo"
          : t("hasta") <
              (cuando === "programar" && !publicado && t("dia")
                ? t("dia")
                : HOY)
            ? "Debe ser el día de publicación o después"
            : undefined,
      dia:
        cuando !== "programar" || publicado
          ? undefined
          : !t("dia")
            ? "Elige el día"
            : t("dia") < HOY || (t("dia") === HOY && Number(t("hora")) <= HORA)
              ? "Elige una fecha y hora futuras"
              : undefined,
    };
    setErr(next);
    const form = e.currentTarget;
    const enfocar = (k: Campo) => {
      const el =
        k === "audiencia"
          ? document.querySelector<HTMLElement>("#audiencia input:checked")
          : (form.elements.namedItem(k) as HTMLElement | null);
      el?.focus();
    };
    const primero = (
      ["titulo", "texto", "adjunto", "audiencia", "hasta", "dia"] as const
    ).find((k) => next[k]);
    if (primero) return enfocar(primero);
    setFallo(null);
    const programar = cuando === "programar" && !publicado;
    guardarM.mutate(
      {
        id: base?.id ?? null,
        input: {
          ...audiencia,
          title: t("titulo"),
          body: t("texto"),
          importantUntil: importante ? t("hasta") : null,
          publishAt: programar
            ? `${t("dia")}T${String(Number(t("hora"))).padStart(2, "0")}:00:00-05:00`
            : null,
          attachment: archivo,
        },
      },
      {
        onSuccess: () =>
          router.push(
            `/administradora/comunicados?hecho=${editando ? (programar ? "programado-editado" : "editado") : programar ? "programado" : "publicado"}`,
          ),
        onError: (er) => {
          const campos = fieldErrors(er, CAMPOS_API);
          const k = (
            ["titulo", "texto", "adjunto", "audiencia", "hasta", "dia"] as const
          ).find((x) => campos[x]);
          if (k) {
            setErr(campos);
            return enfocar(k);
          }
          setFallo(
            isApiError(er) && (er.status === 409 || er.status === 404)
              ? er.title
              : true,
          );
        },
      },
    );
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {fallo === true && (
        <Banner tone="error">
          No pudimos{" "}
          {editando ? "guardar los cambios" : "publicar el comunicado"}. Revisa
          la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.
        </Banner>
      )}
      {typeof fallo === "string" && <Banner tone="error">{fallo}</Banner>}
      {publicado && (
        <Banner tone="info">
          Los residentes lo verán con la marca «Editado».
        </Banner>
      )}

      <Panel title="Comunicado">
        <Field
          label="Título"
          name="titulo"
          defaultValue={base?.title}
          maxLength={80}
          error={err.titulo}
          required
          className="tablet:max-w-reading"
        />
        <TextArea
          label="Texto"
          name="texto"
          defaultValue={base?.body}
          rows={6}
          maxLength={1200}
          error={err.texto}
          required
          className="tablet:max-w-reading"
        />
        <div className="tablet:max-w-reading">
          <FileField
            label="Adjunto"
            name="adjunto"
            accept="application/pdf,image/jpeg,image/png"
            help={
              base?.attachment && !archivo
                ? `Opcional. Ahora: ${base.attachment}. Si subes otro, lo reemplaza.`
                : "Opcional. PDF, JPG o PNG de hasta 10 MB"
            }
            error={errAdjunto ?? err.adjunto}
            onFile={(f) => {
              const malo =
                f && (!TIPOS_ADJUNTO.includes(f.type) || f.size > MAX_ADJUNTO);
              setErrAdjunto(malo ? ERROR_ADJUNTO : undefined);
              setArchivo(f && !malo ? f : null);
            }}
          />
        </div>
        <div className="flex flex-col gap-2">
          <Checkbox
            label="Importante"
            checked={importante}
            onChange={(e) => setImportante(e.target.checked)}
            help="Queda fijo arriba en el Inicio de los residentes."
          />
          {importante && (
            <Field
              label="Fijo hasta"
              name="hasta"
              type="date"
              min={ahoraBogota().dia}
              defaultValue={base?.importantUntil ?? undefined}
              error={err.hasta}
              required
              className="tablet:max-w-filter"
            />
          )}
        </div>
      </Panel>

      <Panel title="Para quién">
        <fieldset
          id="audiencia"
          className="flex flex-col"
          aria-describedby={err.audiencia ? "audiencia-error" : undefined}
        >
          <legend className="sr-only">Audiencia</legend>
          {(
            [
              ["complex", "Todo el conjunto"],
              ["towers", "Torres"],
              ["units", "Unidades"],
            ] as const
          ).map(([v, l]) => (
            <Radio
              key={v}
              name="tipo"
              value={v}
              label={l}
              checked={tipo === v}
              onChange={() => setTipo(v)}
            />
          ))}
        </fieldset>
        {tipo === "towers" && (
          <fieldset className="flex flex-col">
            <legend className="mb-2 type-label">Cuáles torres</legend>
            {torres.map((t) => (
              <Checkbox
                key={t.id}
                label={t.name}
                checked={misTorres.includes(t.id)}
                onChange={(e) =>
                  setMisTorres((l) =>
                    e.target.checked
                      ? [...l, t.id]
                      : l.filter((x) => x !== t.id),
                  )
                }
              />
            ))}
          </fieldset>
        )}
        {tipo === "units" && (
          <div className="flex flex-col gap-2">
            <Combobox
              label="Agregar unidad"
              options={unidades
                .filter((u) => !misUnidades.includes(u.id))
                .map((u) => ({ value: u.id, label: u.label }))}
              value={null}
              onChange={(v) => setMisUnidades((l) => [...l, v])}
              className="tablet:max-w-filter"
            />
            {misUnidades.length > 0 && (
              <ul
                aria-label="Unidades elegidas"
                className="flex flex-wrap gap-2"
              >
                {misUnidades.map((u) => (
                  <li key={u}>
                    <button
                      type="button"
                      onClick={() =>
                        setMisUnidades((l) => l.filter((x) => x !== u))
                      }
                      className="inline-flex min-h-target items-center gap-2 rounded-md border-2 border-border-control px-3 type-label hover:bg-surface-hover active:bg-primary-tint"
                    >
                      {etiqueta(u)}
                      <X size={16} aria-hidden />
                      <span className="sr-only">Quitar</span>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        )}
        <Select
          label="Quiénes"
          value={rol}
          onChange={(e) => setRol(e.target.value as AudienceRole)}
          className="tablet:max-w-reading"
        >
          <option value="all">Propietarios y arrendatarios</option>
          <option value="owner">Solo propietarios</option>
          <option value="tenant">Solo arrendatarios</option>
        </Select>
        <FieldNote id="audiencia-error" error={err.audiencia} />
        {eligio && alcance && (
          <p role="status" className="type-body text-text-secondary">
            {alcance.recipients === 0 ? (
              `Nadie lo va a recibir. No hay residentes con cuenta activa en esa audiencia.${alcance.withoutAccount ? ` ${alcance.withoutAccount === 1 ? "1 residente no tiene" : `${alcance.withoutAccount} residentes no tienen`} cuenta activa.` : ""}`
            ) : (
              <>
                Lo reciben{" "}
                <strong className="text-text">
                  {alcance.recipients === 1
                    ? "1 residente"
                    : `${alcance.recipients} residentes`}
                </strong>
                .
                {alcance.withoutAccount > 0 &&
                  ` ${alcance.withoutAccount === 1 ? "1 no tiene" : `${alcance.withoutAccount} no tienen`} cuenta activa. Avísales por otro medio.`}
              </>
            )}
          </p>
        )}
      </Panel>

      {!publicado && (
        <Panel title="Cuándo">
          <fieldset className="flex flex-col">
            <legend className="sr-only">Cuándo publicar</legend>
            <Radio
              name="cuando"
              value="ahora"
              label="Publicar ahora"
              checked={cuando === "ahora"}
              onChange={() => setCuando("ahora")}
            />
            <Radio
              name="cuando"
              value="programar"
              label="Programar"
              help="Se puede editar o cancelar hasta esa hora."
              checked={cuando === "programar"}
              onChange={() => setCuando("programar")}
            />
          </fieldset>
          {cuando === "programar" && (
            <div className="flex flex-col gap-6 tablet:flex-row tablet:items-start">
              <Field
                label="Día"
                name="dia"
                type="date"
                min={ahoraBogota().dia}
                defaultValue={inicio?.dia}
                error={err.dia}
                required
                className="tablet:w-filter"
              />
              <Select
                label="Hora"
                name="hora"
                defaultValue={inicio?.hora ?? 8}
                className="tablet:w-filter"
              >
                {horas.map((h) => (
                  <option key={h} value={h}>
                    {textoHora(h)}
                  </option>
                ))}
              </Select>
            </div>
          )}
        </Panel>
      )}

      <ActionBar>
        <Button type="submit" loading={guardarM.isPending}>
          {fallo === true
            ? "Reintentar"
            : editando
              ? "Guardar cambios"
              : cuando === "ahora"
                ? "Publicar"
                : "Programar"}
        </Button>
        <ButtonLink
          href={
            base
              ? `/administradora/comunicados/detalle?id=${base.id}`
              : "/administradora/comunicados"
          }
          variant="ghost"
        >
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
