"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { BarraLista } from "@/components/ui/BarraLista";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { MoneyField, Select, TextArea } from "@/components/ui/Field";
import { Filtrar } from "@/components/ui/Filtrar";
import { Pagination } from "@/components/ui/Pagination";
import { Segmented } from "@/components/ui/Segmented";
import { useAviso, type Avisar } from "@/components/ui/useAviso";
import { isApiError } from "@/lib/apiErrors";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { formatCOP } from "@/lib/format";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { EstadoMulta } from "@/modules/fines/EstadoMulta";
import { complexFineService } from "@/modules/fines/services/fineService";
import { useComplexFines, useDecideFine, useFine, useFineAppeals, useUndoFine } from "@/modules/fines/hooks/useFines";
import type { FineRow, FineStatus } from "@/modules/fines/types";
import { useActiveComplexId, useStructure } from "@/modules/residential/hooks/useResidential";

type Vista = "list" | "appeals";
type Accion = "approve" | "reject" | "annul" | "accept" | "dismiss";

const estados: FineStatus[] = ["pendingApproval", "approved", "inAppeal", "final", "charged", "rejected", "dismissed", "annulled"];
const PAGE = 20;

/** A7 Multas (openspec/specs/fines): bandeja con filtros, detalle con historial, decisiones y apelaciones. */
export function Multas() {
  const t = useTranslations("multas");
  const listo = useRequireSession();
  const { id } = useActiveComplexId();
  const complexId = listo ? id : null;
  const [vista, setVista] = useState<Vista>("list");
  const [estado, setEstado] = useState<FineStatus | "">("");
  const [torre, setTorre] = useState("");
  const [pagina, setPagina] = useState(1);
  const lista = useComplexFines(complexId, estado || undefined, torre || undefined, pagina, PAGE);
  const apelaciones = useFineAppeals(complexId);
  const estructura = useStructure(complexId, undefined, 1, 1);
  const [abierta, setAbierta] = useState<string | null>(null);
  const { avisar, aviso } = useAviso();

  const q = vista === "list" ? lista : apelaciones;
  const pendientes = lista.data?.pendingApproval ?? 0;
  const filas = vista === "list" ? (lista.data?.page.items ?? []) : (apelaciones.data ?? []);
  const columnas: Column<FineRow>[] = [
    { key: "unidad", header: t("cols.unit"), mobile: "title", render: (f) => f.unit },
    { key: "falta", header: t("cols.offense"), render: (f) => f.offense },
    { key: "estado", header: t("cols.status"), mobile: "status", render: (f) => <EstadoMulta status={f.status} /> },
    { key: "valor", header: t("cols.amount"), numeric: true, emphasis: true, render: (f) => (f.amount === null ? t("noAmount") : formatCOP(f.amount)) },
    { key: "fecha", header: t("cols.proposed"), render: (f) => fechaCorta(f.proposedAt) },
  ];

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );

  return (
    <>
      <Segmented
        label={t("filters.view")}
        value={vista}
        onChange={setVista}
        options={[
          { value: "list", label: t("filters.list") },
          { value: "appeals", label: t("filters.appeals") },
        ]}
      />
      {vista === "list" && estado !== "pendingApproval" && pendientes > 0 && (
        <Banner action={<Button size="sm" variant="secondary" onClick={() => { setEstado("pendingApproval"); setTorre(""); setPagina(1); }}>{t("filters.showPending")}</Button>}>
          {t("filters.pending", { count: pendientes })}
        </Banner>
      )}
      {vista === "list" && (
        <BarraLista
          filtro={
            <Filtrar
              grupos={[
                {
                  label: t("filters.status"),
                  options: [{ value: "", label: t("filters.allStatuses") }, ...estados.map((s) => ({ value: s, label: t(`status.${s}`) }))],
                  value: estado,
                  porDefecto: "",
                  onChange: (v) => { setEstado(v as FineStatus | ""); setPagina(1); },
                },
              ]}
            />
          }
        >
          <Select className="tablet:max-w-80" label={t("filters.tower")} value={torre} onChange={(e) => { setTorre(e.target.value); setPagina(1); }}>
            <option value="">{t("filters.allTowers")}</option>
            {(estructura.data?.towers ?? []).map((x) => (
              <option key={x.id} value={x.id}>{x.name}</option>
            ))}
          </Select>
        </BarraLista>
      )}
      <DataTable
        caption={vista === "list" ? t("title") : t("filters.appeals")}
        columns={columnas}
        rows={filas}
        rowKey={(f) => f.id}
        loading={!q.data}
        actions={(f) => (
          <Button size="sm" variant="ghost" onClick={() => setAbierta(f.id)}>
            {t("open")} <span className="sr-only">{f.offense} | {f.unit}</span>
          </Button>
        )}
        empty={
          vista === "list" ? (
            <EmptyState title={t("empty.title")} description={t("empty.description")} />
          ) : (
            <EmptyState title={t("empty.appealsTitle")} description={t("empty.appealsDescription")} />
          )
        }
      />
      {vista === "list" && lista.data && (
        <Pagination page={pagina} pageSize={PAGE} total={lista.data.page.totalCount} onChange={setPagina} label={t("title")} />
      )}
      <Detalle complexId={complexId} id={abierta} onClose={() => setAbierta(null)} avisar={avisar} />
      {aviso}
    </>
  );
}

/** Detalle de una multa con su historial y las decisiones que su estado permite. */
function Detalle({ complexId, id, onClose, avisar }: { complexId: string | null; id: string | null; onClose: () => void; avisar: Avisar }) {
  const t = useTranslations("multas");
  const q = useFine(complexId, id);
  const decidir = useDecideFine(complexId);
  const deshacer = useUndoFine(complexId);
  const [accion, setAccion] = useState<Accion | null>(null);
  const [valor, setValor] = useState("");
  const [motivo, setMotivo] = useState("");
  const [error, setError] = useState("");
  const [campo, setCampo] = useState("");
  const f = q.data;

  function cerrar() {
    setAccion(null);
    setError("");
    setCampo("");
    onClose();
  }

  function enviar() {
    const monto = Number(valor);
    if (accion === "approve" && !(monto > 0)) return setCampo(t("decide.amountRequired"));
    if (accion !== "approve" && !motivo.trim()) return setCampo(t("decide.reasonRequired"));
    setCampo("");
    decidir.mutate(
      { id: id!, action: accion!, amount: accion === "approve" ? monto : undefined, reason: motivo.trim() },
      {
        onSuccess: () => {
          setValor("");
          setMotivo("");
          cerrar();
          // Anular no se deshace: la multa ya salió de su cuota.
          avisar(t(`done.${accion!}`), accion === "annul" ? undefined : () => deshacer.mutateAsync(id!));
        },
        // Un 409 (ya la decidieron, ya se cobró) trae su título listo para mostrar.
        onError: (e) => setError(isApiError(e) && e.status === 409 ? [e.title, e.detail].filter(Boolean).join(". ") : t("decide.failed")),
      },
    );
  }

  async function abrirArchivo(apelacion: boolean) {
    window.open(await complexFineService.file(complexId!, id!, apelacion), "_blank", "noopener");
  }

  const porAprobar = f?.status === "pendingApproval";
  const enApelacion = f?.status === "inAppeal";
  const principal: Accion | null = porAprobar ? "approve" : enApelacion ? "accept" : null;
  const anulable = f && ["approved", "inAppeal", "final"].includes(f.status);
  const confirm = { approve: t("decide.confirmApprove"), reject: t("decide.confirmReject"), annul: t("decide.confirmAnnul"), accept: t("decide.confirmAccept"), dismiss: t("decide.confirmRejectAppeal") };

  return (
    <>
      <Dialog
        open={id !== null && accion === null}
        onOpenChange={(o) => !o && cerrar()}
        title={f ? `${f.offense} | ${f.unit}` : t("title")}
        description={f ? t("detail.proposedBy", { name: f.proposedBy, date: fechaConAnio(f.proposedAt) }) : undefined}
        footer={
          <>
            {principal && (
              <Button onClick={() => { setError(""); setAccion(principal); }}>{principal === "approve" ? t("decide.approve") : t("decide.acceptAppeal")}</Button>
            )}
            <Button variant="ghost" onClick={cerrar}>{t("close")}</Button>
          </>
        }
        destructive={
          porAprobar ? (
            <Button variant="danger" onClick={() => { setError(""); setAccion("reject"); }}>{t("decide.reject")}</Button>
          ) : enApelacion ? (
            <Button variant="danger" onClick={() => { setError(""); setAccion("dismiss"); }}>{t("decide.rejectAppeal")}</Button>
          ) : anulable ? (
            <Button variant="danger" onClick={() => { setError(""); setAccion("annul"); }}>{t("decide.annul")}</Button>
          ) : undefined
        }
      >
        {q.isError ? (
          <Banner tone="error">{t("loadError")}</Banner>
        ) : !f ? null : (
          <div className="flex flex-col gap-4">
            <p className="flex items-center gap-2"><EstadoMulta status={f.status} /> <span className="type-body font-medium">{f.amount === null ? t("noAmount") : formatCOP(f.amount)}</span></p>
            <section>
              <h3 className="type-label">{t("detail.description")}</h3>
              <p className="type-body">{f.description}</p>
            </section>
            {f.hasEvidence && (
              <Button size="sm" variant="secondary" onClick={() => void abrirArchivo(false)}>{t("detail.evidence")}: {t("detail.openFile")}</Button>
            )}
            {f.status === "approved" && f.appealDeadline && <p className="type-body-sm text-text-secondary">{t("detail.deadline", { date: fechaConAnio(f.appealDeadline) })}</p>}
            {f.appealReason && (
              <section>
                <h3 className="type-label">{t("detail.appealTitle")}</h3>
                <p className="type-body">{f.appealReason}</p>
                {f.hasAppealFile && <Button size="sm" variant="secondary" onClick={() => void abrirArchivo(true)}>{t("detail.appealFile")}: {t("detail.openFile")}</Button>}
              </section>
            )}
            <section>
              <h3 className="type-label">{t("detail.history")}</h3>
              <ol className="flex flex-col gap-1">
                {f.events.map((e, i) => (
                  <li key={i} className="type-body-sm">
                    {fechaCorta(e.at)} | {t(`event.${e.kind}`)} | {e.by}
                    {e.reason && e.reason !== f.appealReason ? `: ${e.reason}` : ""}
                  </li>
                ))}
              </ol>
            </section>
          </div>
        )}
      </Dialog>

      <Dialog
        open={accion !== null}
        onOpenChange={(o) => !o && setAccion(null)}
        title={accion ? confirm[accion] : ""}
        description={f ? `${f.offense} | ${f.unit}` : undefined}
        footer={
          <>
            <Button variant={accion === "approve" || accion === "accept" ? "primary" : "danger"} loading={decidir.isPending} onClick={enviar}>
              {accion ? confirm[accion] : ""}
            </Button>
            <Button variant="ghost" onClick={() => setAccion(null)}>{t("decide.back")}</Button>
          </>
        }
      >
        <div className="flex flex-col gap-4">
          {error && <Banner tone="error">{error}</Banner>}
          {accion === "approve" ? (
            <MoneyField label={t("decide.amount")} help={t("decide.amountHelp")} name="valor" value={valor} error={campo} onValueChange={setValor} />
          ) : (
            <TextArea label={t("decide.reason")} name="motivo" maxLength={500} value={motivo} error={campo} onChange={(e) => setMotivo(e.target.value)} />
          )}
        </div>
      </Dialog>
    </>
  );
}
