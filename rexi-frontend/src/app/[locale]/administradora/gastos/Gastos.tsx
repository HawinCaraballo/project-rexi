"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Plus } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { BarraLista } from "@/components/ui/BarraLista";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Estado } from "@/components/ui/Estado";
import { Field, MoneyField, Select, TextArea } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { Filtrar } from "@/components/ui/Filtrar";
import { Pagination } from "@/components/ui/Pagination";
import { Segmented } from "@/components/ui/Segmented";
import { useAviso, type Avisar } from "@/components/ui/useAviso";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta, hoy, nombrePeriodo } from "@/lib/fechas";
import { formatCOP } from "@/lib/format";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { EstadoGasto } from "@/modules/expenses/EstadoGasto";
import {
  useBudget,
  useCreateCategory,
  useExpense,
  useExpenseCategories,
  useExpenseReport,
  useExpenses,
  useReserveFund,
  useSaveBudget,
  useSaveExpense,
  useSaveReserveFund,
  useUndoVoidExpense,
  useVoidExpense,
} from "@/modules/expenses/hooks/useExpenses";
import { expenseService } from "@/modules/expenses/services/expenseService";
import type { Expense, ExpenseStatus, ReserveKind } from "@/modules/expenses/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";

type Vista = "list" | "budget" | "report";

const PAGE = 20;

/** Meses AAAA-MM del año de `mes`, de enero a diciembre. */
const mesesDelAnio = (anio: string) => Array.from({ length: 12 }, (_, i) => `${anio}-${String(i + 1).padStart(2, "0")}`);

/** A7 Gastos (openspec/changes/control-de-gastos; *Supuesto* hasta que el CEO apruebe el alcance): lista, presupuesto y reporte. */
export function Gastos() {
  const t = useTranslations("gastos");
  const listo = useRequireSession();
  const { id } = useActiveComplexId();
  const complexId = listo ? id : null;
  const [vista, setVista] = useState<Vista>("list");
  const [abierto, setAbierto] = useState(false);
  const { avisar, aviso } = useAviso();
  const alta = { abierto, onCerrar: () => setAbierto(false), avisar };
  // Una acción principal por vista, siempre en el encabezado. El reporte solo se consulta.
  const accion = {
    list: <Button icon={Plus} onClick={() => setAbierto(true)}>{t("register")}</Button>,
    budget: <Button onClick={() => setAbierto(true)}>{t("budget.edit")}</Button>,
    report: undefined,
  }[vista];
  return (
    <>
      <PageTitle title={t("title")} description={t("description")} aside={accion} />
      <Segmented
        label={t("views.label")}
        value={vista}
        onChange={(v) => { setVista(v); setAbierto(false); }}
        options={[
          { value: "list", label: t("views.list") },
          { value: "budget", label: t("views.budget") },
          { value: "report", label: t("views.report") },
        ]}
      />
      {vista === "list" && <Lista complexId={complexId} {...alta} />}
      {vista === "budget" && <Presupuesto complexId={complexId} {...alta} />}
      {vista === "report" && <Reporte complexId={complexId} />}
      {aviso}
    </>
  );
}

/** La acción principal vive en el encabezado de la página; cada vista abre su propio formulario. */
type Alta = { complexId: string | null; abierto: boolean; onCerrar: () => void; avisar: Avisar };

function ErrorCarga({ onRetry }: { onRetry: () => void }) {
  const t = useTranslations("gastos");
  return (
    <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={onRetry}>{t("retry")}</Button>}>
      {t("loadError")}
    </Banner>
  );
}

// ───────────── Lista ─────────────

function Lista({ complexId, abierto: registrando, onCerrar, avisar }: Alta) {
  const t = useTranslations("gastos");
  const anio = hoy().slice(0, 4);
  const [mes, setMes] = useState("");
  const [categoria, setCategoria] = useState("");
  const [estado, setEstado] = useState<ExpenseStatus | "">("");
  const [pagina, setPagina] = useState(1);
  const [abierto, setAbierto] = useState<string | null>(null);
  const [editando, setEditando] = useState<Expense | null>(null);
  const categorias = useExpenseCategories(complexId);
  const q = useExpenses(complexId, { month: mes || undefined, categoryId: categoria || undefined, status: estado || undefined }, pagina, PAGE);

  const columnas: Column<Expense>[] = [
    { key: "fecha", header: t("cols.date"), mobile: "title", render: (x) => fechaCorta(x.date) },
    { key: "categoria", header: t("cols.category"), render: (x) => x.category },
    { key: "proveedor", header: t("cols.supplier"), render: (x) => x.supplier },
    {
      key: "estado",
      header: t("cols.status"),
      mobile: "status",
      render: (x) => (x.noBudget ? <Estado tono="espera">{t("noBudget")}</Estado> : <EstadoGasto status={x.status} />),
    },
    { key: "valor", header: t("cols.amount"), numeric: true, emphasis: true, render: (x) => formatCOP(x.amount) },
  ];

  if (q.isError && !q.data) return <ErrorCarga onRetry={() => void q.refetch()} />;

  return (
    <>
      <BarraLista
        filtro={
          <Filtrar
            grupos={[
              {
                label: t("filters.status"),
                options: [
                  { value: "", label: t("filters.allStatuses") },
                  { value: "active", label: t("status.active") },
                  { value: "voided", label: t("status.voided") },
                ],
                value: estado,
                porDefecto: "",
                onChange: (v) => { setEstado(v as ExpenseStatus | ""); setPagina(1); },
              },
            ]}
          />
        }
      >
        <div className="flex flex-col gap-3 tablet:max-w-160 tablet:flex-row">
          <Select label={t("filters.month")} value={mes} onChange={(e) => { setMes(e.target.value); setPagina(1); }}>
            <option value="">{t("filters.allMonths")}</option>
            {mesesDelAnio(anio).map((m) => (
              <option key={m} value={m}>{nombrePeriodo(m)}</option>
            ))}
          </Select>
          <Select label={t("filters.category")} value={categoria} onChange={(e) => { setCategoria(e.target.value); setPagina(1); }}>
            <option value="">{t("filters.allCategories")}</option>
            {(categorias.data ?? []).map((c) => (
              <option key={c.id} value={c.id}>{c.name}</option>
            ))}
          </Select>
        </div>
      </BarraLista>
      {/* Los anulados no suman: con ese filtro el total sería siempre $ 0. */}
      {q.data && estado !== "voided" && (
        <dl>
          <Datum label={t("total")} strong numeric>{formatCOP(q.data.total)}</Datum>
        </dl>
      )}
      <DataTable
        caption={t("title")}
        columns={columnas}
        rows={q.data?.page.items ?? []}
        rowKey={(x) => x.id}
        loading={!q.data}
        actions={(x) => (
          <Button size="sm" variant="ghost" onClick={() => setAbierto(x.id)}>
            {t("open")} <span className="sr-only">{x.description} | {fechaCorta(x.date)}</span>
          </Button>
        )}
        empty={<EmptyState title={t("empty.title")} description={t("empty.description")} />}
      />
      {q.data && <Pagination page={pagina} pageSize={PAGE} total={q.data.page.totalCount} onChange={setPagina} label={t("title")} />}
      <Detalle complexId={complexId} id={abierto} onClose={() => setAbierto(null)} onEdit={(x) => { setAbierto(null); setEditando(x); }} avisar={avisar} />
      <Formulario complexId={complexId} gasto={registrando ? "nuevo" : editando} onClose={() => { onCerrar(); setEditando(null); }} avisar={avisar} />
    </>
  );
}

// ───────────── Registrar o corregir ─────────────

function Formulario({ complexId, gasto, onClose, avisar }: { complexId: string | null; gasto: Expense | "nuevo" | null; onClose: () => void; avisar: Avisar }) {
  // La clave reinicia el formulario cada vez que se abre otro gasto.
  const open = gasto !== null;
  return open ? <FormularioAbierto key={gasto === "nuevo" ? "nuevo" : gasto.id} complexId={complexId} gasto={gasto} onClose={onClose} avisar={avisar} /> : null;
}

function FormularioAbierto({ complexId, gasto, onClose, avisar }: { complexId: string | null; gasto: Expense | "nuevo"; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("gastos");
  const categorias = useExpenseCategories(complexId);
  const guardar = useSaveExpense(complexId);
  const actual = gasto === "nuevo" ? null : gasto;
  const [categoria, setCategoria] = useState(actual?.categoryId ?? "");
  const [descripcion, setDescripcion] = useState(actual?.description ?? "");
  const [proveedor, setProveedor] = useState(actual?.supplier ?? "");
  const [fecha, setFecha] = useState(actual?.date ?? "");
  const [valor, setValor] = useState(actual ? String(actual.amount) : "");
  const [soporte, setSoporte] = useState<File | null>(null);
  const [errores, setErrores] = useState<Record<string, string>>({});
  const [error, setError] = useState("");

  function enviar() {
    const e: Record<string, string> = {};
    if (!categoria) e.categoryId = t("form.categoryRequired");
    if (!descripcion.trim()) e.description = t("form.descriptionRequired");
    if (!proveedor.trim()) e.supplier = t("form.supplierRequired");
    if (!fecha) e.date = t("form.dateRequired");
    else if (fecha > hoy()) e.date = t("form.dateFuture");
    if (!(Number(valor) > 0)) e.amount = t("form.amountRequired");
    setErrores(e);
    if (Object.keys(e).length) return;
    const form = new FormData();
    form.append("categoryId", categoria);
    form.append("description", descripcion.trim());
    form.append("supplier", proveedor.trim());
    form.append("date", fecha);
    form.append("amount", String(Number(valor)));
    if (soporte) form.append("support", soporte);
    setError("");
    guardar.mutate(
      { id: actual?.id, form },
      {
        onSuccess: () => {
          onClose();
          avisar(t(actual ? "done.edited" : "done.registered"));
        },
        onError: (err) => {
          const campos = fieldErrors(err, { categoryId: "categoryId", description: "description", supplier: "supplier", date: "date", amount: "amount" });
          if (Object.keys(campos).length) return setErrores(campos as Record<string, string>);
          setError(isApiError(err) && (err.status === 409 || err.status === 422) ? [err.title, err.detail].filter(Boolean).join(". ") : t("form.failed"));
        },
      },
    );
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={actual ? t("form.editTitle") : t("form.newTitle")}
      description={t("form.description")}
      footer={
        <>
          <Button loading={guardar.isPending} onClick={enviar}>{actual ? t("form.saveEdit") : t("form.save")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        <Select label={t("form.category")} help={t("form.categoryHelp")} value={categoria} error={errores.categoryId} onChange={(e) => setCategoria(e.target.value)}>
          <option value="">{t("form.chooseCategory")}</option>
          {(categorias.data ?? []).map((c) => (
            <option key={c.id} value={c.id}>{c.name}</option>
          ))}
        </Select>
        <Field label={t("form.descriptionLabel")} name="descripcion" maxLength={200} value={descripcion} error={errores.description} onChange={(e) => setDescripcion(e.target.value)} />
        <Field label={t("form.supplier")} help={t("form.supplierHelp")} name="proveedor" maxLength={120} value={proveedor} error={errores.supplier} onChange={(e) => setProveedor(e.target.value)} />
        <Field label={t("form.date")} name="fecha" type="date" max={hoy()} value={fecha} error={errores.date} onChange={(e) => setFecha(e.target.value)} />
        <MoneyField label={t("form.amount")} name="valor" value={valor} error={errores.amount} onValueChange={setValor} />
        <FileField
          label={t("form.support")}
          accept="application/pdf,image/jpeg,image/png"
          cta={t("form.supportCta")}
          help={actual?.hasSupport ? t("form.supportReplace") : t("form.supportHelp")}
          onFile={setSoporte}
        />
      </div>
    </Dialog>
  );
}

function NuevaCategoria({ complexId, open, onClose, avisar }: { complexId: string | null; open: boolean; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("gastos");
  const crear = useCreateCategory(complexId);
  const [nombre, setNombre] = useState("");
  const [error, setError] = useState("");

  function cerrar() {
    setNombre("");
    setError("");
    onClose();
  }

  function enviar() {
    if (!nombre.trim()) return setError(t("category.required"));
    setError("");
    crear.mutate(nombre.trim(), {
      onSuccess: () => {
        cerrar();
        avisar(t("done.category"));
      },
      onError: (e) => setError(fieldErrors(e, { name: "name" }).name ?? t("category.failed")),
    });
  }

  return (
    <Dialog
      open={open}
      onOpenChange={(o) => !o && cerrar()}
      title={t("category.title")}
      description={t("category.description")}
      footer={
        <>
          <Button loading={crear.isPending} onClick={enviar}>{t("category.save")}</Button>
          <Button variant="ghost" onClick={cerrar}>{t("cancel")}</Button>
        </>
      }
    >
      <Field label={t("category.name")} name="categoria" maxLength={60} value={nombre} error={error} onChange={(e) => setNombre(e.target.value)} />
    </Dialog>
  );
}

// ───────────── Detalle y anulación ─────────────

function Detalle({ complexId, id, onClose, onEdit, avisar }: { complexId: string | null; id: string | null; onClose: () => void; onEdit: (x: Expense) => void; avisar: Avisar }) {
  const t = useTranslations("gastos");
  const q = useExpense(complexId, id);
  const anular = useVoidExpense(complexId);
  const deshacer = useUndoVoidExpense(complexId);
  const [anulando, setAnulando] = useState(false);
  const [motivo, setMotivo] = useState("");
  const [campo, setCampo] = useState("");
  const [error, setError] = useState("");
  const x = q.data?.expense;

  function cerrar() {
    setAnulando(false);
    setMotivo("");
    setCampo("");
    setError("");
    onClose();
  }

  function confirmar() {
    if (!motivo.trim()) return setCampo(t("void.required"));
    setCampo("");
    anular.mutate(
      { id: id!, reason: motivo.trim() },
      {
        onSuccess: () => {
          const anulado = id!;
          cerrar();
          avisar(t("done.voided"), () => deshacer.mutateAsync(anulado));
        },
        // Un 409 (ya estaba anulado) trae su título listo para mostrar.
        onError: (e) => setError(isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(". ") : t("void.failed")),
      },
    );
  }

  async function abrirSoporte() {
    window.open(await expenseService.support(complexId!, id!), "_blank", "noopener");
  }

  return (
    <>
      <Dialog
        open={id !== null && !anulando}
        onOpenChange={(o) => !o && cerrar()}
        title={x ? `${x.description} | ${fechaConAnio(x.date)}` : t("title")}
        description={x ? `${x.category} | ${x.supplier}` : undefined}
        footer={
          <>
            {x?.status === "active" && <Button onClick={() => onEdit(x)}>{t("detail.edit")}</Button>}
            <Button variant="ghost" onClick={cerrar}>{t("close")}</Button>
          </>
        }
        destructive={x?.status === "active" ? <Button variant="danger" onClick={() => setAnulando(true)}>{t("void.action")}</Button> : undefined}
      >
        {q.isError ? (
          <Banner tone="error">{t("loadError")}</Banner>
        ) : !x ? null : (
          <div className="flex flex-col gap-4">
            <p className="flex items-center gap-2">
              <EstadoGasto status={x.status} />
              {x.noBudget && <Estado tono="espera">{t("noBudget")}</Estado>}
              <span className="type-body font-medium">{formatCOP(x.amount)}</span>
            </p>
            {x.voidReason && <p className="type-body">{t("detail.voidReason", { reason: x.voidReason })}</p>}
            {x.hasSupport && <Button size="sm" variant="secondary" onClick={() => void abrirSoporte()}>{t("detail.support")}: {t("detail.openFile")}</Button>}
            <section>
              <h3 className="type-label">{t("detail.history")}</h3>
              <ol className="flex flex-col gap-1">
                {q.data!.events.map((e, i) => (
                  <li key={i} className="type-body-sm">
                    {fechaCorta(e.at)} | {t(`event.${e.kind}`)} | {e.by}
                    {e.detail ? `: ${e.detail}` : ""}
                  </li>
                ))}
              </ol>
            </section>
          </div>
        )}
      </Dialog>

      <Dialog
        open={anulando}
        onOpenChange={(o) => !o && setAnulando(false)}
        title={t("void.title")}
        description={t("void.description")}
        footer={
          <>
            <Button variant="danger" loading={anular.isPending} onClick={confirmar}>{t("void.confirm")}</Button>
            <Button variant="ghost" onClick={() => setAnulando(false)}>{t("void.back")}</Button>
          </>
        }
      >
        <div className="flex flex-col gap-4">
          {error && <Banner tone="error">{error}</Banner>}
          <TextArea label={t("void.reason")} name="motivo" maxLength={300} value={motivo} error={campo} onChange={(e) => setMotivo(e.target.value)} />
        </div>
      </Dialog>
    </>
  );
}

// ───────────── Presupuesto ─────────────

function Presupuesto({ complexId, abierto, onCerrar, avisar }: Alta) {
  const t = useTranslations("gastos");
  const actual = Number(hoy().slice(0, 4));
  const [anio, setAnio] = useState(actual);
  const [nuevaCategoria, setNuevaCategoria] = useState(false);
  const q = useBudget(complexId, anio);
  const filas = q.data?.rows ?? [];

  if (q.isError && !q.data) return <ErrorCarga onRetry={() => void q.refetch()} />;

  return (
    <>
      <BarraLista filtro={<Button variant="secondary" onClick={() => setNuevaCategoria(true)}>{t("category.add")}</Button>}>
        <Select className="tablet:max-w-80" label={t("budget.year")} value={String(anio)} onChange={(e) => setAnio(Number(e.target.value))}>
          {[actual - 1, actual, actual + 1].map((a) => (
            <option key={a} value={a}>{a}</option>
          ))}
        </Select>
      </BarraLista>
      <DataTable
        caption={t("budget.title", { year: anio })}
        columns={[
          { key: "cat", header: t("cols.category"), mobile: "title", render: (r) => r.category },
          { key: "pres", header: t("budget.budgeted"), numeric: true, render: (r) => formatCOP(r.budgeted) },
          { key: "ejec", header: t("budget.executed"), numeric: true, render: (r) => formatCOP(r.executed) },
          { key: "disp", header: t("budget.available"), numeric: true, emphasis: true, render: (r) => formatCOP(r.available) },
          {
            key: "pct",
            header: t("budget.percent"),
            mobile: "status",
            render: (r) => (r.noBudget ? <Estado tono="espera">{t("noBudget")}</Estado> : r.percent === null ? t("budget.none") : `${r.percent} %`),
          },
        ]}
        rows={filas}
        rowKey={(r) => r.categoryId}
        loading={!q.data}
        empty={<EmptyState title={t("budget.emptyTitle")} description={t("budget.emptyDescription")} />}
      />
      {q.data && (
        <p className="type-body font-medium">
          {t("budget.totals", { budgeted: formatCOP(q.data.totalBudgeted), executed: formatCOP(q.data.totalExecuted) })}
        </p>
      )}
      <FondoReserva complexId={complexId} avisar={avisar} />
      {abierto && q.data && <EditarPresupuesto key={anio} complexId={complexId} anio={anio} filas={filas} onClose={onCerrar} avisar={avisar} />}
      <NuevaCategoria complexId={complexId} open={nuevaCategoria} onClose={() => setNuevaCategoria(false)} avisar={avisar} />
    </>
  );
}

function EditarPresupuesto({
  complexId,
  anio,
  filas,
  onClose,
  avisar,
}: {
  complexId: string | null;
  anio: number;
  filas: { categoryId: string; category: string; budgeted: number }[];
  onClose: () => void;
  avisar: Avisar;
}) {
  const t = useTranslations("gastos");
  const guardar = useSaveBudget(complexId, anio);
  const [valores, setValores] = useState<Record<string, string>>(() => Object.fromEntries(filas.map((f) => [f.categoryId, f.budgeted ? String(f.budgeted) : ""])));
  const [error, setError] = useState("");

  function enviar() {
    setError("");
    guardar.mutate(
      filas.filter((f) => Number(valores[f.categoryId]) > 0).map((f) => ({ categoryId: f.categoryId, amount: Number(valores[f.categoryId]) })),
      { onSuccess: () => { onClose(); avisar(t("done.budget")); }, onError: () => setError(t("budget.failed")) },
    );
  }

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t("budget.editTitle", { year: anio })}
      description={t("budget.editDescription")}
      footer={
        <>
          <Button loading={guardar.isPending} onClick={enviar}>{t("budget.save")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {error && <Banner tone="error">{error}</Banner>}
        {filas.map((f) => (
          <MoneyField key={f.categoryId} label={f.category} name={`pres-${f.categoryId}`} value={valores[f.categoryId] ?? ""} onValueChange={(v) => setValores((p) => ({ ...p, [f.categoryId]: v }))} />
        ))}
      </div>
    </Dialog>
  );
}

function FondoReserva({ complexId, avisar }: { complexId: string | null; avisar: Avisar }) {
  const t = useTranslations("gastos");
  const q = useReserveFund(complexId);
  const guardar = useSaveReserveFund(complexId);
  const [tipo, setTipo] = useState<ReserveKind | "none" | null>(null);
  const [valor, setValor] = useState<string | null>(null);
  const [error, setError] = useState("");
  const kind = tipo ?? q.data?.kind ?? "none";
  const num = valor ?? (q.data ? String(q.data.value) : "");

  function enviar() {
    if (kind !== "none" && !(Number(num) > 0)) return setError(kind === "percent" ? t("reserve.percentRequired") : t("reserve.amountRequired"));
    setError("");
    guardar.mutate(
      { kind, value: kind === "none" ? undefined : Number(num) },
      { onSuccess: () => avisar(t("reserve.saved")), onError: (e) => setError(fieldErrors(e, { value: "value", kind: "kind" }).value ?? t("reserve.failed")) },
    );
  }

  return (
    <Panel title={t("reserve.title")}>
      <p className="type-body-sm text-text-secondary">{t("reserve.description")}</p>
      <div className="flex flex-col gap-4 tablet:flex-row tablet:items-end">
        <Select label={t("reserve.kind")} value={kind} onChange={(e) => { setTipo(e.target.value as ReserveKind | "none"); }}>
          <option value="none">{t("reserve.none")}</option>
          <option value="percent">{t("reserve.percent")}</option>
          <option value="fixed">{t("reserve.fixed")}</option>
        </Select>
        {kind === "percent" && <Field label={t("reserve.percentLabel")} name="porcentaje" inputMode="decimal" value={num} error={error} onChange={(e) => { setValor(e.target.value.replace(",", ".")); }} />}
        {kind === "fixed" && <MoneyField label={t("reserve.amountLabel")} name="valor-fondo" value={num} error={error} onValueChange={setValor} />}
        <Button loading={guardar.isPending} onClick={enviar}>{t("reserve.save")}</Button>
      </div>
      {kind === "none" && error && <Banner tone="error">{error}</Banner>}
    </Panel>
  );
}

// ───────────── Reporte ─────────────

function Reporte({ complexId }: { complexId: string | null }) {
  const t = useTranslations("gastos");
  const hoyMes = hoy().slice(0, 7);
  const anio = hoyMes.slice(0, 4);
  const [desde, setDesde] = useState(`${anio}-01`);
  const [hasta, setHasta] = useState(`${anio}-12`);
  const malo = hasta < desde;
  const q = useExpenseReport(complexId, desde, hasta, !malo);
  const r = q.data;

  if (q.isError && !r) return <ErrorCarga onRetry={() => void q.refetch()} />;

  return (
    <>
      <div className="flex flex-col gap-4 tablet:flex-row tablet:items-end">
        <Select label={t("report.from")} value={desde} onChange={(e) => setDesde(e.target.value)}>
          {mesesDelAnio(anio).map((m) => (
            <option key={m} value={m}>{nombrePeriodo(m)}</option>
          ))}
        </Select>
        <Select label={t("report.to")} value={hasta} error={malo ? t("report.rangeError") : undefined} onChange={(e) => setHasta(e.target.value)}>
          {mesesDelAnio(anio).map((m) => (
            <option key={m} value={m}>{nombrePeriodo(m)}</option>
          ))}
        </Select>
      </div>
      <DataTable
        caption={t("report.title")}
        columns={[
          { key: "mes", header: t("report.month"), mobile: "title", render: (m) => nombrePeriodo(m.month) },
          { key: "gastos", header: t("report.expenses"), numeric: true, emphasis: true, render: (m) => formatCOP(m.total) },
          { key: "recaudo", header: t("report.collected"), numeric: true, render: (m) => formatCOP(m.collected) },
        ]}
        rows={r?.months ?? []}
        rowKey={(m) => m.month}
        loading={!r && !malo}
        empty={<EmptyState title={t("empty.title")} description={t("empty.description")} />}
      />
      {r && (
        <>
          <p className="type-body font-medium">{t("report.totals", { expenses: formatCOP(r.total), collected: formatCOP(r.totalCollected) })}</p>
          {r.byCategory.length > 0 && (
            <Panel title={t("report.byCategory")}>
              <ul className="flex flex-col gap-1">
                {r.byCategory.map((c) => (
                  <li key={c.categoryId} className="type-body flex justify-between gap-4">
                    <span>{c.category}</span>
                    <span className="font-medium">{formatCOP(c.amount)}</span>
                  </li>
                ))}
              </ul>
            </Panel>
          )}
          {r.reserve && (
            <Panel title={t("reserve.title")}>
              <p className="type-body">{t("report.reserveBalance", { amount: formatCOP(r.reserve.balance) })}</p>
              <ul className="flex flex-col gap-1">
                {r.reserve.months.map((m) => (
                  <li key={m.month} className="type-body-sm">{nombrePeriodo(m.month)} | {formatCOP(m.contribution)} | {formatCOP(m.balance)}</li>
                ))}
              </ul>
            </Panel>
          )}
        </>
      )}
    </>
  );
}
