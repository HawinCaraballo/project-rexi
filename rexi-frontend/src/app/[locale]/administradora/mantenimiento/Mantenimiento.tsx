"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Plus } from "@phosphor-icons/react";
import { PageTitle } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { BarraLista } from "@/components/ui/BarraLista";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Field, Select, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Filtrar } from "@/components/ui/Filtrar";
import { Pagination } from "@/components/ui/Pagination";
import { Segmented } from "@/components/ui/Segmented";
import { useAviso, type Avisar } from "@/components/ui/useAviso";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta, hoy } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { EstadoProveedor, EstadoTarea, EstadoTicket } from "@/modules/maintenance/Estados";
import {
  useAreas, useChangeTask, useCreateTicket, usePreventiveTasks, useProviders, useSaveProvider, useSaveTask, useSetProviderActive, useTicket, useTicketAction, useTickets, useUndoTicket,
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
  const [creando, setCreando] = useState(false);
  const { avisar, fallo, aviso } = useAviso();
  const nuevo = { tickets: t("new"), providers: t("providers.new"), preventive: t("preventive.new") }[vista];
  const alta = { creando, onCreado: () => setCreando(false), avisar };
  return (
    <>
      <PageTitle title={t("title")} description={t("description")} aside={<Button icon={Plus} onClick={() => setCreando(true)}>{nuevo}</Button>} />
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
      {vista === "tickets" && <Solicitudes complexId={complexId} {...alta} />}
      {vista === "providers" && <Proveedores complexId={complexId} {...alta} fallo={fallo} />}
      {vista === "preventive" && <Preventivo complexId={complexId} {...alta} fallo={fallo} />}
      {aviso}
    </>
  );
}

/** «Nueva…» vive en el encabezado de la página; cada vista abre su propio formulario. */
type Alta = { complexId: string | null; creando: boolean; onCreado: () => void; avisar: Avisar };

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

function Solicitudes({ complexId, creando, onCreado, avisar }: Alta) {
  const t = useTranslations("mantenimiento");
  const [estado, setEstado] = useState<TicketStatus | "">("");
  const [zona, setZona] = useState("");
  const [pagina, setPagina] = useState(1);
  const [abierta, setAbierta] = useState<string | null>(null);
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
      <div className="flex flex-col gap-2">
        <p id="ayuda-zona" className="type-body-sm text-text-secondary">{t("filters.areaHelp")}</p>
        <BarraLista
          filtro={
            <Filtrar
              grupos={[
                {
                  label: t("filters.status"),
                  options: [{ value: "", label: t("filters.all") }, ...ESTADOS.map((s) => ({ value: s, label: t(`status.${s}`) }))],
                  value: estado,
                  porDefecto: "",
                  onChange: (v) => { setEstado(v as TicketStatus | ""); setPagina(1); },
                },
              ]}
            />
          }
        >
          {/* La zona no va dentro de «Filtrar»: son tantas como tenga el conjunto y el menú no tendría fin. */}
          <Select className="tablet:max-w-80" label={t("filters.area")} aria-describedby="ayuda-zona" value={zona} onChange={(e) => { setZona(e.target.value); setPagina(1); }}>
            <option value="">{t("filters.allAreas")}</option>
            {(zonas.data ?? []).map((a) => (
              <option key={a.area} value={a.area}>{a.area} ({a.tickets})</option>
            ))}
          </Select>
        </BarraLista>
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
      {creando && <NuevaSolicitud complexId={complexId} onClose={onCreado} avisar={avisar} />}
      <DetalleSolicitud complexId={complexId} id={abierta} onClose={() => setAbierta(null)} avisar={avisar} />
    </>
  );
}

function NuevaSolicitud({ complexId, onClose, avisar }: { complexId: string | null; onClose: () => void; avisar: Avisar }) {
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
      onSuccess: () => {
        onClose();
        avisar(t("done.created"));
      },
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

function DetalleSolicitud({ complexId, id, onClose, avisar }: { complexId: string | null; id: string | null; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("mantenimiento");
  const q = useTicket(complexId, id);
  const proveedores = useProviders(complexId);
  const accion = useTicketAction(complexId);
  const deshacer = useUndoTicket(complexId);
  const [guardado, setGuardado] = useState("");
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
    setGuardado("");
    onClose();
  }

  function ejecutar(v: Parameters<typeof accion.mutate>[0]) {
    setError("");
    setGuardado("");
    setCampo("");
    accion.mutate(v, {
      onSuccess: () => {
        // La nota no cierra el detalle: se confirma ahí mismo. Un cambio de estado cierra y se puede deshacer.
        if (v.kind === "note") {
          setNota("");
          return setGuardado(t("done.note"));
        }
        const primera = s === "new";
        cerrar();
        const revertir = () => deshacer.mutateAsync(v.id);
        // Reasignar no vuelve al proveedor anterior: se corrige eligiéndolo otra vez.
        if (v.kind === "assign") return avisar(t(primera ? "done.assigned" : "done.reassigned"), primera ? revertir : undefined);
        avisar(t(`done.${v.status as "inProgress" | "resolved" | "closed"}`), revertir);
      },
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
          <p role="status" className="type-body empty:hidden">{guardado}</p>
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

function Proveedores({ complexId, creando, onCreado, avisar, fallo }: Alta & { fallo: (m: string) => void }) {
  const t = useTranslations("mantenimiento");
  const q = useProviders(complexId);
  const cambiar = useSetProviderActive(complexId);
  const [edicion, setEdicion] = useState<Provider | null>(null);
  const cerrar = () => (creando ? onCreado() : setEdicion(null));

  function alternar(p: Provider) {
    cambiar.mutate(
      { id: p.id, active: !p.active },
      {
        onSuccess: () => avisar(t(p.active ? "done.providerOff" : "done.providerOn"), () => cambiar.mutateAsync({ id: p.id, active: p.active })),
        onError: (e) => fallo(mensaje(e, t("failed"))),
      },
    );
  }

  const columnas: Column<Provider>[] = [
    { key: "nombre", header: t("providers.name"), mobile: "title", emphasis: true, wide: true, icon: false, render: (p) => p.name },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (p) => <EstadoProveedor active={p.active} /> },
    { key: "especialidad", header: t("providers.specialty"), render: (p) => p.specialty },
    { key: "contacto", header: t("providers.contact"), wide: true, render: (p) => p.contact },
  ];

  if (q.isError && !q.data) return <ErrorCarga onRetry={() => void q.refetch()} />;

  return (
    <>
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
            <Button size="sm" variant="ghost" loading={cambiar.isPending} onClick={() => alternar(p)}>
              {p.active ? t("providers.deactivate") : t("providers.activate")} <span className="sr-only">{p.name}</span>
            </Button>
          </div>
        )}
        empty={<EmptyState title={t("providers.emptyTitle")} description={t("providers.emptyDescription")} />}
      />
      {(creando || edicion) && <FormProveedor key={edicion?.id ?? "nuevo"} complexId={complexId} actual={edicion} onClose={cerrar} avisar={avisar} />}
    </>
  );
}

function FormProveedor({ complexId, actual, onClose, avisar }: { complexId: string | null; actual: Provider | null; onClose: () => void; avisar: Avisar }) {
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
        onSuccess: () => {
          onClose();
          avisar(t("done.providerSaved"));
        },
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

function Preventivo({ complexId, creando, onCreado, avisar, fallo }: Alta & { fallo: (m: string) => void }) {
  const t = useTranslations("mantenimiento");
  const q = usePreventiveTasks(complexId);
  const cambiar = useChangeTask(complexId);
  const [edicion, setEdicion] = useState<PreventiveTask | null>(null);
  const cerrar = () => (creando ? onCreado() : setEdicion(null));

  function alternar(r: PreventiveTask) {
    const pausada = r.state === "paused";
    cambiar.mutate(
      { id: r.id, action: pausada ? "resume" : "pause" },
      {
        onSuccess: () => avisar(t(pausada ? "done.taskResumed" : "done.taskPaused"), () => cambiar.mutateAsync({ id: r.id, action: pausada ? "pause" : "resume" })),
        onError: (e) => fallo(mensaje(e, t("failed"))),
      },
    );
  }

  const columnas: Column<PreventiveTask>[] = [
    { key: "zona", header: t("cols.area"), mobile: "title", emphasis: true, render: (r) => r.area },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (r) => <EstadoTarea state={r.state} /> },
    { key: "tarea", header: t("preventive.task"), wide: true, render: (r) => r.description },
    { key: "cada", header: t("preventive.every"), render: (r) => t("preventive.everyValue", { n: r.every, unit: r.unit }) },
    { key: "proxima", header: t("preventive.next"), render: (r) => fechaConAnio(r.nextDate) },
  ];

  if (q.isError && !q.data) return <ErrorCarga onRetry={() => void q.refetch()} />;

  return (
    <>
      <Banner tone="info">{t("preventive.notice")}</Banner>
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
              <Button size="sm" variant="ghost" loading={cambiar.isPending} onClick={() => alternar(r)}>
                {r.state === "paused" ? t("preventive.resume") : t("preventive.pause")} <span className="sr-only">{r.area}</span>
              </Button>
            </div>
          )
        }
        empty={<EmptyState title={t("preventive.emptyTitle")} description={t("preventive.emptyDescription")} />}
      />
      {(creando || edicion) && <FormTarea key={edicion?.id ?? "nueva"} complexId={complexId} actual={edicion} onClose={cerrar} avisar={avisar} />}
    </>
  );
}

function FormTarea({ complexId, actual, onClose, avisar }: { complexId: string | null; actual: PreventiveTask | null; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("mantenimiento");
  const guardar = useSaveTask(complexId);
  const retirar = useChangeTask(complexId);
  const [retirando, setRetirando] = useState(false);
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
        onSuccess: () => {
          onClose();
          avisar(t("done.taskSaved"));
        },
        onError: (err) => {
          const campos = fieldErrors(err, { area: "area", description: "description", every: "every", nextDate: "nextDate" });
          if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
          setError(mensaje(err, t("failed")));
        },
      },
    );
  }

  function retirarla() {
    retirar.mutate(
      { id: actual!.id, action: "retire" },
      {
        onSuccess: () => {
          onClose();
          avisar(t("done.taskRetired"));
        },
        onError: (e) => setError(mensaje(e, t("failed"))),
      },
    );
  }

  // Retirar no tiene vuelta atrás, así que se confirma.
  if (retirando)
    return (
      <Dialog
        open
        onOpenChange={(o) => !o && setRetirando(false)}
        title={t("preventive.retire")}
        description={t("preventive.retireDescription")}
        footer={
          <>
            <Button variant="danger" loading={retirar.isPending} onClick={retirarla}>{t("preventive.retire")}</Button>
            <Button variant="ghost" onClick={() => { setError(""); setRetirando(false); }}>{t("back")}</Button>
          </>
        }
      >
        {error && <Banner tone="error">{error}</Banner>}
      </Dialog>
    );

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
          <Button variant="danger" onClick={() => { setError(""); setRetirando(true); }}>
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
