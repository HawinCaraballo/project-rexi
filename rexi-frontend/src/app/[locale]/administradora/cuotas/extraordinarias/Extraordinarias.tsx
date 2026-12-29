"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Plus } from "@phosphor-icons/react";
import { PageTitle } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Estado } from "@/components/ui/Estado";
import { Field, MoneyField, TextArea } from "@/components/ui/Field";
import { Segmented } from "@/components/ui/Segmented";
import { useAviso } from "@/components/ui/useAviso";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { nombrePeriodo } from "@/lib/fechas";
import { formatCOP } from "@/lib/format";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useCancelExtraordinaryFee, useExtraordinaryFees, useSaveExtraordinaryFee } from "@/modules/finance/hooks/useFees";
import type { ExtraordinaryFee, ExtraordinarySplit } from "@/modules/finance/types";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { RepartoPorUnidad } from "./RepartoPorUnidad";

type Campos = "name" | "chargeDate" | "amount" | "reason" | "actReference";
type Borrador = { name: string; reason: string; actReference: string; chargeDate: string; split: ExtraordinarySplit; amount: string };

const vacio: Borrador = { name: "", reason: "", actReference: "", chargeDate: "", split: "byCoefficient", amount: "" };

const hoy = () => new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" });

/** A5 Cuotas extraordinarias (openspec/changes/cuota-extraordinaria): lista, alta, edición y cancelación. */
export function Extraordinarias() {
  const t = useTranslations("extraordinarias");
  const listo = useRequireSession();
  const { id } = useActiveComplexId();
  const complexId = listo ? id : null;
  const q = useExtraordinaryFees(complexId);
  const guardar = useSaveExtraordinaryFee(complexId ?? "");
  const cancelar = useCancelExtraordinaryFee(complexId ?? "");

  const [editando, setEditando] = useState<{ id: string | null } | null>(null);
  const [form, setForm] = useState<Borrador>(vacio);
  const [errores, setErrores] = useState<Partial<Record<Campos, string>>>({});
  const [falla, setFalla] = useState("");
  const [cancelando, setCancelando] = useState<ExtraordinaryFee | null>(null);
  const [motivo, setMotivo] = useState("");
  const [fallaCancelar, setFallaCancelar] = useState("");
  const { avisar, aviso } = useAviso();

  const columnas: Column<ExtraordinaryFee>[] = [
    { key: "nombre", header: t("cols.name"), mobile: "title", wide: true, icon: false, render: (f) => f.name },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (f) => <Estado>{t(`status.${f.status}`)}</Estado> },
    { key: "mes", header: t("cols.month"), render: (f) => nombrePeriodo(f.period) },
    {
      key: "total",
      header: t("cols.total"),
      numeric: true,
      emphasis: true,
      // El reparto va bajo el total: con su propia columna la tabla no cabía y cortaba el valor.
      render: (f) => (
        <>
          {formatCOP(f.totalAmount)}
          <span className="block type-caption font-normal text-text-secondary">
            {f.split === "fixedPerUnit" ? t("perUnit", { amount: formatCOP(f.amount) }) : t("split.byCoefficient")}
          </span>
        </>
      ),
    },
  ];

  function abrir(f: ExtraordinaryFee | null) {
    setErrores({});
    setFalla("");
    setForm(f ? { name: f.name, reason: f.reason ?? "", actReference: f.actReference ?? "", chargeDate: f.chargeDate, split: f.split, amount: String(f.amount) } : vacio);
    setEditando({ id: f?.id ?? null });
  }

  function enviar() {
    const monto = Number(form.amount);
    const next: Partial<Record<Campos, string>> = {
      name: form.name.trim() ? undefined : t("form.requiredName"),
      chargeDate: form.chargeDate ? undefined : t("form.requiredDate"),
      amount: monto > 0 ? undefined : t("form.requiredAmount"),
    };
    setErrores(next);
    if (next.name || next.chargeDate || next.amount) return;
    guardar.mutate(
      {
        id: editando!.id,
        body: { name: form.name.trim(), reason: form.reason.trim() || undefined, actReference: form.actReference.trim() || undefined, chargeDate: form.chargeDate, split: form.split, amount: monto },
      },
      {
        onSuccess: () => {
          setEditando(null);
          avisar(t("saved"));
        },
        onError: (e) => {
          const campos = fieldErrors(e, { name: "name", chargeDate: "chargeDate", amount: "amount", reason: "reason", actReference: "actReference" } as const);
          if (Object.keys(campos).length) setErrores(campos);
          // Un 409 (ya hay cuotas en ese mes, ya está cobrada) trae su título listo para mostrar.
          else setFalla(isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(". ") : t("form.failed"));
        },
      },
    );
  }

  if (q.isError && !q.data)
    return (
      <>
        <PageTitle title={t("title")} description={t("description")} />
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
          {t("loadError")}
        </Banner>
      </>
    );

  const monto = Number(form.amount) || 0;
  const porUnidad = form.split === "fixedPerUnit";

  return (
    <>
      <PageTitle title={t("title")} description={t("description")} aside={<Button icon={Plus} onClick={() => abrir(null)}>{t("add")}</Button>} />
      <DataTable
        caption={t("title")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(f) => f.id}
        loading={!q.data}
        actions={(f) => (
          <div className="flex flex-wrap gap-2">
            {f.canEdit && (
              <Button size="sm" variant="ghost" onClick={() => abrir(f)}>
                {t("edit")} <span className="sr-only">{f.name}</span>
              </Button>
            )}
            {f.canCancel && (
              <Button
                size="sm"
                variant="ghost"
                onClick={() => {
                  setMotivo("");
                  setFallaCancelar("");
                  setCancelando(f);
                }}
              >
                {t("cancelAction")} <span className="sr-only">{f.name}</span>
              </Button>
            )}
          </div>
        )}
        empty={<EmptyState title={t("emptyTitle")} description={t("emptyDescription")} />}
      />

      <Dialog
        open={editando !== null}
        onOpenChange={(o) => !o && setEditando(null)}
        title={editando?.id ? t("form.editTitle") : t("form.createTitle")}
        description={t("form.description")}
        footer={
          <>
            <Button type="submit" form="extraordinaria" loading={guardar.isPending}>
              {t("form.save")}
            </Button>
            <Button variant="ghost" onClick={() => setEditando(null)}>
              {t("form.cancel")}
            </Button>
          </>
        }
      >
        <form
          id="extraordinaria"
          noValidate
          className="flex flex-col gap-4"
          onSubmit={(e) => {
            e.preventDefault();
            enviar();
          }}
        >
          {falla && <Banner tone="error">{falla}</Banner>}
          <Field label={t("form.name")} name="name" maxLength={120} value={form.name} error={errores.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
          <TextArea label={t("form.reason")} name="reason" maxLength={500} value={form.reason} error={errores.reason} onChange={(e) => setForm({ ...form, reason: e.target.value })} />
          <Field label={t("form.act")} name="actReference" maxLength={120} value={form.actReference} error={errores.actReference} onChange={(e) => setForm({ ...form, actReference: e.target.value })} />
          <Field label={t("form.date")} name="chargeDate" type="date" min={hoy()} value={form.chargeDate} error={errores.chargeDate} onChange={(e) => setForm({ ...form, chargeDate: e.target.value })} />
          <div className="flex flex-col gap-2">
            {/* El grupo ya se llama así para el lector de pantalla. */}
            <p aria-hidden className="type-label">{t("form.splitLabel")}</p>
            <Segmented
              label={t("form.splitLabel")}
              value={form.split}
              onChange={(split) => setForm({ ...form, split })}
              options={[
                { value: "byCoefficient", label: t("split.byCoefficient") },
                { value: "fixedPerUnit", label: t("split.fixedPerUnit") },
              ]}
            />
          </div>
          <MoneyField label={porUnidad ? t("form.amountUnit") : t("form.amountTotal")} name="amount" value={form.amount} error={errores.amount} onValueChange={(amount) => setForm({ ...form, amount })} />
          {monto > 0 && (
            <p className="type-body text-text-secondary">
              {porUnidad ? t("form.previewFixed", { amount: formatCOP(monto) }) : t("form.previewCoefficient", { amount: formatCOP(monto) })}
            </p>
          )}
          {monto > 0 && !porUnidad && complexId && <RepartoPorUnidad key={monto} complexId={complexId} amount={monto} />}
        </form>
      </Dialog>

      <Dialog
        open={cancelando !== null}
        onOpenChange={(o) => !o && setCancelando(null)}
        title={t("cancelDialog.title", { name: cancelando?.name ?? "" })}
        description={t("cancelDialog.description")}
        footer={
          <>
            <Button
              variant="danger"
              loading={cancelar.isPending}
              onClick={() =>
                cancelar.mutate(
                  { id: cancelando!.id, reason: motivo.trim() || undefined },
                  {
                    onSuccess: () => {
                      setCancelando(null);
                      avisar(t("cancelled"));
                    },
                    onError: (e) => setFallaCancelar(isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(". ") : t("cancelDialog.failed")),
                  },
                )
              }
            >
              {t("cancelDialog.confirm")}
            </Button>
            <Button variant="ghost" onClick={() => setCancelando(null)}>
              {t("cancelDialog.back")}
            </Button>
          </>
        }
      >
        <div className="flex flex-col gap-4">
          {fallaCancelar && <Banner tone="error">{fallaCancelar}</Banner>}
          <TextArea label={t("cancelDialog.reason")} name="motivo" maxLength={200} value={motivo} onChange={(e) => setMotivo(e.target.value)} />
        </div>
      </Dialog>
      {aviso}
    </>
  );
}
