"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Field, Select, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Pagination } from "@/components/ui/Pagination";
import { Segmented } from "@/components/ui/Segmented";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta, hoy } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { EstadoProveedor, EstadoTarea, EstadoTicket } from "@/modules/maintenance/Estados";
import {
  useAreas, useChangeTask, useCreateTicket, usePreventiveTasks, useProviders, useSaveProvider, useSaveTask, useSetProviderActive, useTicket, useTicketAction, useTickets,
} from "@/modules/maintenance/hooks/useMaintenance";
import { maintenanceService } from "@/modules/maintenance/services/maintenanceService";
import type { PeriodUnit, PreventiveTask, Provider, TicketRow, TicketStatus } from "@/modules/maintenance/types";

type Vista = "tickets" | "providers" | "preventive";
const PAGE = 20;
const ESTADOS: TicketStatus[] = ["new", "assigned", "inProgress", "resolved", "closed"];

/** A8 Mantenimiento (openspec/changes/tickets-mantenimiento; *Supuesto* hasta que el CEO apruebe el alcance): solicitudes, proveedores y preventivo. */
export function Mantenimiento() {
  const t = useTranslations("mantenimiento");
  const listo = useRequireSession();
  const { id } = useActiveComplexId();
  const complexId = listo ? id : null;
  const [vista, setVista] = useState<Vista>("tickets");
  return (
    <>
      <Segmented
        label={t("views.label")}
        value={vista}
        onChange={setVista}
        options={[
          { value: "tickets", label: t("views.tickets") },
          { value: "providers", label: t("views.providers") },
          { value: "preventive", label: t("views.preventive") },
        ]}
      />
      {vista === "tickets" && <Solicitudes complexId={complexId} />}
      {vista === "providers" && <Proveedores complexId={complexId} />}
      {vista === "preventive" && <Preventivo complexId={complexId} />}
    </>
  );
}

function ErrorCarga({ onRetry }: { onRetry: () => void }) {
  const t = useTranslations("mantenimiento");
  return (
    <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={onRetry}>{t("retry")}</Button>}>
      {t("loadError")}
    </Banner>
  );
}

/** Un 409 trae su título y el siguiente paso listos para mostrar. */
function mensaje(e: unknown, fallback: string) {
  return isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(" ") : fallback;
}

// ───────────── Solicitudes ─────────────

function Solicitudes({ complexId }: { complexId: string | null }) {
  const t = useTranslations("mantenimiento");
  const [estado, setEstado] = useState<TicketStatus | "">("");
  const [zona, setZona] = useState("");
  const [pagina, setPagina] = useState(1);
  const [abierta, setAbierta] = useState<string | null>(null);
  const [nueva, setNueva] = useState(false);
  const q = useTickets(complexId, { status: estado || undefined, area: zona || undefined }, pagina, PAGE);
  const zonas = useAreas(complexId);

  const columnas: Column<TicketRow>[] = [
    { key: "codigo", header: t("cols.code"), emphasis: true, render: (r) => r.code },
    { key: "zona", header: t("cols.area"), mobile: "title", render: (r) => r.area },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (r) => <EstadoTicket status={r.status} /> },
    { key: "proveedor", header: t("cols.provider"), render: (r) => r.provider ?? "" },
    { key: "fecha", header: t("cols.created"), render: (r) => fechaCorta(r.createdAt) },
  ];

  if (q.isError && !q.data) return <ErrorCarga onRetry={() => void q.refetch()} />;

  return (
    <>
      <div className="flex flex-wrap items-end gap-3">
        <Select label={t("filters.status")} value={estado} onChange={(e) => { setEstado(e.target.value as TicketStatus | ""); setPagina(1); }}>
          <option value="">{t("filters.all")}</option>
          {ESTADOS.map((s) => (
            <option key={s} value={s}>{t(`status.${s}`)}</option>
          ))}
        </Select>
        <Select label={t("filters.area")} help={t("filters.areaHelp")} value={zona} onChange={(e) => { setZona(e.target.value); setPagina(1); }}>
          <option value="">{t("filters.allAreas")}</option>
          {(zonas.data ?? []).map((a) => (
            <option key={a.area} value={a.area}>{a.area} ({a.tickets})</option>
          ))}
        </Select>
        <Button onClick={() => setNueva(true)}>{t("new")}</Button>
      </div>
      <DataTable
        caption={t("views.tickets")}
        columns={columnas}
        rows={q.data?.items ?? []}
        rowKey={(r) => r.id}
        loading={!q.data}
        actions={(r) => (
          <Button size="sm" variant="ghost" onClick={() => setAbierta(r.id)}>
            {t("open")} <span className="sr-only">{r.code}</span>
          </Button>
        )}
        empty={<EmptyState title={t("empty.title")} description={t("empty.description")} />}
      />
      {q.data && <Pagination page={pagina} pageSize={PAGE} total={q.data.total} onChange={setPagina} label={t("views.tickets")} />}
      {nueva && <NuevaSolicitud complexId={complexId} onClose={() => setNueva(false)} />}
      <DetalleSolicitud complexId={complexId} id={abierta} onClose={() => setAbierta(null)} />
    </>
  );
}

function NuevaSolicitud({ complexId, onClose }: { complexId: string | null; onClose: () => void }) {
  const t = useTranslations("mantenimiento");
  const crear = useCreateTicket(complexId);
  const zonas = useAreas(complexId);
  const [zona, setZona] = useState("");
  const [descripcion, setDescripcion] = useState("");
  const [foto, setFoto] = useState<File | null>(null);
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    if (!zona.trim()) e.area = t("form.areaRequired");
    if (descripcion.trim().length < 10) e.description = t("form.descriptionShort");
    setErrores(e);
    if (Object.keys(e).length) return;
    setError("");
    const form = new FormData();
    form.set("area", zona.trim());
    form.set("description", descripcion.trim());
    if (foto) form.set("photo", foto);
    crear.mutate(form, {
      onSuccess: onClose,
      onError: (err) => {
        const campos = fieldErrors(err, { area: "area", description: "description" });
        if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
        setError(t("form.failed"));
      },
    });
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t("form.title")}
      footer={
        <>
          <Button loading={crear.isPending} onClick={enviar}>{t("form.send")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <Field label={t("form.area")} help={t("form.areaHelp")} name="zona" maxLength={100} list="zonas-mantenimiento" value={zona} error={errores.area} onChange={(e) => setZona(e.target.value)} />
        <datalist id="zonas-mantenimiento">
          {(zonas.data ?? []).map((a) => (
            <option key={a.area} value={a.area} />
          ))}
        </datalist>
        <TextArea label={t("form.description")} name="descripcion" maxLength={1000} value={descripcion} error={errores.description} onChange={(e) => setDescripcion(e.target.value)} />
        <FileField label={t("form.photo")} accept="image/jpeg,image/png,image/webp,image/heic" cta={t("form.photoCta")} help={t("form.photoHelp")} onFile={setFoto} />
      </div>
    </Dialog>
  );
}

function DetalleSolicitud({ complexId, id, onClose }: { complexId: string | null; id: string | null; onClose: () => void }) {
  const t = useTranslations("mantenimiento");
  const q = useTicket(complexId, id);
  const proveedores = useProviders(complexId);
  const accion = useTicketAction(complexId);
  const [proveedor, setProveedor] = useState("");
  const [nota, setNota] = useState("");
  const [campo, setCampo] = useState("");
  const [error, setError] = useState("");
  const d = q.data;
  const s = d?.ticket.status;

  function cerrar() {
    setProveedor("");
    setNota("");
    setCampo("");
    setError("");
    onClose();
  }

  function ejecutar(v: Parameters<typeof accion.mutate>[0]) {
    setError("");
    setCampo("");
    accion.mutate(v, {
      onSuccess: () => setNota(""),
      onError: (e) => setError(mensaje(e, t("failed"))),
    });
  }

  const siguiente: { status: TicketStatus; label: string } | null =
    s === "assigned" ? { status: "inProgress", label: t("actions.start") } : s === "inProgress" ? { status: "resolved", label: t("actions.resolve") } : s === "resolved" ? { status: "closed", label: t("actions.close") } : null;

  async function verFoto() {
    window.open(await maintenanceService.photo(complexId!, id!), "_blank", "noopener");
  }

  return (
    <Dialog
      open={id !== null}
      onOpenChange={(o) => !o && cerrar()}
      title={d ? `${d.ticket.code} | ${d.ticket.area}` : t("title")}
      description={d ? `${d.ticket.requestedBy} | ${fechaConAnio(d.ticket.createdAt)}` : undefined}
      footer={
        <>
          {siguiente && <Button loading={accion.isPending} onClick={() => ejecutar({ id: id!, kind: "status", status: siguiente.status, note: nota.trim() || undefined })}>{siguiente.label}</Button>}
          <Button variant="ghost" onClick={cerrar}>{t("close")}</Button>
        </>
      }
    >
      {q.isError ? (
        <Banner tone="error">{t("loadError")}</Banner>
      ) : !d ? null : (
        <div className="flex flex-col gap-4">
          {error && <Banner tone="error">{error}</Banner>}
          <p className="flex flex-wrap items-center gap-2">
            <EstadoTicket status={d.ticket.status} />
            {d.ticket.preventive && <span className="type-body-sm text-text-secondary">{t("preventiveTag")}</span>}
          </p>
          <p className="type-body">{d.ticket.description}</p>
          {d.ticket.hasPhoto && (
            <div>
              <Button size="sm" variant="secondary" onClick={() => void verFoto()}>{t("seePhoto")}</Button>
            </div>
          )}
          {(s === "new" || s === "assigned") && (
            <div className="flex flex-wrap items-end gap-2">
              <Select label={t("actions.provider")} value={proveedor} error={campo} onChange={(e) => setProveedor(e.target.value)}>
                <option value="">{t("actions.chooseProvider")}</option>
                {(proveedores.data ?? []).filter((p) => p.active).map((p) => (
                  <option key={p.id} value={p.id}>{p.name} ({p.specialty})</option>
                ))}
              </Select>
              <Button
                variant="secondary"
                loading={accion.isPending}
                onClick={() => (proveedor ? ejecutar({ id: id!, kind: "assign", providerId: proveedor, note: nota.trim() || undefined }) : setCampo(t("actions.providerRequired")))}
              >
                {s === "new" ? t("actions.assign") : t("actions.reassign")}
              </Button>
            </div>
          )}
          {s !== "closed" && (
            <div className="flex flex-col gap-2">
              <TextArea label={t("actions.note")} help={t("actions.noteHelp")} name="nota" maxLength={300} value={nota} onChange={(e) => setNota(e.target.value)} />
              <div>
                <Button size="sm" variant="secondary" disabled={!nota.trim()} onClick={() => ejecutar({ id: id!, kind: "note", note: nota.trim() })}>{t("actions.saveNote")}</Button>
              </div>
            </div>
          )}
          <section aria-label={t("log")}>
            <h3 className="type-label mb-2">{t("log")}</h3>
            <ul className="flex flex-col gap-2">
              {d.events.map((e, i) => (
                <li key={i} className="type-body-sm">
                  <span className="font-semibold">{t(`events.${e.kind}`)}</span> | {e.by} | {fechaCorta(e.at)}
                  {e.detail && <span className="block text-text-secondary">{e.detail}</span>}
                </li>
              ))}
            </ul>
          </section>
        </div>
      )}
    </Dialog>
  );
}

// ───────────── Proveedores ─────────────

function Proveedores({ complexId }: { complexId: string | null }) {
  const t = useTranslations("mantenimiento");
  const q = useProviders(complexId);
  const cambiar = useSetProviderActive(complexId);
  const [edicion, setEdicion] = useState<Provider | "nuevo" | null>(null);

  const columnas: Column<Provider>[] = [
    { key: "nombre", header: t("providers.name"), mobile: "title", emphasis: true, render: (p) => p.name },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (p) => <EstadoProveedor active={p.active} /> },
    { key: "especialidad", header: t("providers.specialty"), render: (p) => p.specialty },
    { key: "contacto", header: t("providers.contact"), render: (p) => p.contact },
  ];

  if (q.isError && !q.data) return <ErrorCarga onRetry={() => void q.refetch()} />;

  return (
    <>
      <div>
        <Button onClick={() => setEdicion("nuevo")}>{t("providers.new")}</Button>
      </div>
      <DataTable
        caption={t("views.providers")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(p) => p.id}
        loading={!q.data}
        actions={(p) => (
          <div className="flex gap-2">
            <Button size="sm" variant="ghost" onClick={() => setEdicion(p)}>
              {t("edit")} <span className="sr-only">{p.name}</span>
            </Button>
            <Button size="sm" variant="ghost" loading={cambiar.isPending} onClick={() => cambiar.mutate({ id: p.id, active: !p.active })}>
              {p.active ? t("providers.deactivate") : t("providers.activate")} <span className="sr-only">{p.name}</span>
            </Button>
          </div>
        )}
        empty={<EmptyState title={t("providers.emptyTitle")} description={t("providers.emptyDescription")} />}
      />
      {edicion && <FormProveedor key={edicion === "nuevo" ? "nuevo" : edicion.id} complexId={complexId} actual={edicion === "nuevo" ? null : edicion} onClose={() => setEdicion(null)} />}
    </>
  );
}

function FormProveedor({ complexId, actual, onClose }: { complexId: string | null; actual: Provider | null; onClose: () => void }) {
  const t = useTranslations("mantenimiento");
  const guardar = useSaveProvider(complexId);
  const [nombre, setNombre] = useState(actual?.name ?? "");
  const [especialidad, setEspecialidad] = useState(actual?.specialty ?? "");
  const [contacto, setContacto] = useState(actual?.contact ?? "");
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    if (!nombre.trim()) e.name = t("providers.nameRequired");
    if (!especialidad.trim()) e.specialty = t("providers.specialtyRequired");
    if (!contacto.trim()) e.contact = t("providers.contactRequired");
    setErrores(e);
    if (Object.keys(e).length) return;
    setError("");
    guardar.mutate(
      { id: actual?.id, name: nombre.trim(), specialty: especialidad.trim(), contact: contacto.trim() },
      {
        onSuccess: onClose,
        onError: (err) => {
          const campos = fieldErrors(err, { name: "name", specialty: "specialty", contact: "contact" });
          if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
          setError(t("failed"));
        },
      },
    );
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={actual ? t("providers.editTitle") : t("providers.new")}
      footer={
        <>
          <Button loading={guardar.isPending} onClick={enviar}>{t("save")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <Field label={t("providers.name")} name="nombre" maxLength={120} value={nombre} error={errores.name} onChange={(e) => setNombre(e.target.value)} />
        <Field label={t("providers.specialty")} name="especialidad" maxLength={80} value={especialidad} error={errores.specialty} onChange={(e) => setEspecialidad(e.target.value)} />
        <Field label={t("providers.contact")} help={t("providers.contactHelp")} name="contacto" maxLength={120} value={contacto} error={errores.contact} onChange={(e) => setContacto(e.target.value)} />
      </div>
    </Dialog>
  );
}

// ───────────── Preventivo ─────────────

function Preventivo({ complexId }: { complexId: string | null }) {
  const t = useTranslations("mantenimiento");
  const q = usePreventiveTasks(complexId);
  const cambiar = useChangeTask(complexId);
  const [edicion, setEdicion] = useState<PreventiveTask | "nueva" | null>(null);

  const columnas: Column<PreventiveTask>[] = [
    { key: "zona", header: t("cols.area"), mobile: "title", emphasis: true, render: (r) => r.area },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (r) => <EstadoTarea state={r.state} /> },
    { key: "tarea", header: t("preventive.task"), render: (r) => r.description },
    { key: "cada", header: t("preventive.every"), render: (r) => t("preventive.everyValue", { n: r.every, unit: t(`units.${r.unit}`) }) },
    { key: "proxima", header: t("preventive.next"), render: (r) => fechaConAnio(r.nextDate) },
  ];

  if (q.isError && !q.data) return <ErrorCarga onRetry={() => void q.refetch()} />;

  return (
    <>
      <Banner tone="info">{t("preventive.notice")}</Banner>
      <div>
        <Button onClick={() => setEdicion("nueva")}>{t("preventive.new")}</Button>
      </div>
      <DataTable
        caption={t("views.preventive")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(r) => r.id}
        loading={!q.data}
        actions={(r) =>
          r.state === "retired" ? null : (
            <div className="flex gap-2">
              <Button size="sm" variant="ghost" onClick={() => setEdicion(r)}>
                {t("edit")} <span className="sr-only">{r.area}</span>
              </Button>
              <Button size="sm" variant="ghost" loading={cambiar.isPending} onClick={() => cambiar.mutate({ id: r.id, action: r.state === "paused" ? "resume" : "pause" })}>
                {r.state === "paused" ? t("preventive.resume") : t("preventive.pause")} <span className="sr-only">{r.area}</span>
              </Button>
            </div>
          )
        }
        empty={<EmptyState title={t("preventive.emptyTitle")} description={t("preventive.emptyDescription")} />}
      />
      {edicion && <FormTarea key={edicion === "nueva" ? "nueva" : edicion.id} complexId={complexId} actual={edicion === "nueva" ? null : edicion} onClose={() => setEdicion(null)} />}
    </>
  );
}

function FormTarea({ complexId, actual, onClose }: { complexId: string | null; actual: PreventiveTask | null; onClose: () => void }) {
  const t = useTranslations("mantenimiento");
  const guardar = useSaveTask(complexId);
  const retirar = useChangeTask(complexId);
  const [zona, setZona] = useState(actual?.area ?? "");
  const [descripcion, setDescripcion] = useState(actual?.description ?? "");
  const [cada, setCada] = useState(String(actual?.every ?? 1));
  const [unidad, setUnidad] = useState<PeriodUnit>(actual?.unit ?? "months");
  const [fecha, setFecha] = useState(actual?.nextDate ?? "");
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    const n = Number(cada);
    if (!zona.trim()) e.area = t("form.areaRequired");
    if (!descripcion.trim()) e.description = t("preventive.descriptionRequired");
    if (!Number.isInteger(n) || n < 1 || n > 365) e.every = t("preventive.everyInvalid");
    if (!fecha) e.nextDate = t("preventive.nextRequired");
    else if (fecha < hoy()) e.nextDate = t("preventive.nextPast");
    setErrores(e);
    if (Object.keys(e).length) return;
    setError("");
    guardar.mutate(
      { id: actual?.id, body: { area: zona.trim(), description: descripcion.trim(), every: n, unit: unidad, nextDate: fecha } },
      {
        onSuccess: onClose,
        onError: (err) => {
          const campos = fieldErrors(err, { area: "area", description: "description", every: "every", nextDate: "nextDate" });
          if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
          setError(mensaje(err, t("failed")));
        },
      },
    );
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={actual ? t("preventive.editTitle") : t("preventive.new")}
      footer={
        <>
          <Button loading={guardar.isPending} onClick={enviar}>{t("save")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
      destructive={
        actual ? (
          <Button variant="danger" loading={retirar.isPending} onClick={() => retirar.mutate({ id: actual.id, action: "retire" }, { onSuccess: onClose, onError: (e) => setError(mensaje(e, t("failed"))) })}>
            {t("preventive.retire")}
          </Button>
        ) : undefined
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <Field label={t("form.area")} name="zona" maxLength={100} value={zona} error={errores.area} onChange={(e) => setZona(e.target.value)} />
        <TextArea label={t("preventive.task")} name="tarea" maxLength={500} value={descripcion} error={errores.description} onChange={(e) => setDescripcion(e.target.value)} />
        <div className="grid grid-cols-2 gap-3">
          <Field label={t("preventive.every")} name="cada" type="number" min={1} max={365} value={cada} error={errores.every} onChange={(e) => setCada(e.target.value)} />
          <Select label={t("preventive.unit")} value={unidad} onChange={(e) => setUnidad(e.target.value as PeriodUnit)}>
            <option value="days">{t("units.days")}</option>
            <option value="months">{t("units.months")}</option>
            <option value="years">{t("units.years")}</option>
          </Select>
        </div>
        <Field label={t("preventive.next")} help={t("preventive.nextHelp")} name="proxima" type="date" min={hoy()} value={fecha} error={errores.nextDate} onChange={(e) => setFecha(e.target.value)} />
      </div>
    </Dialog>
  );
}
