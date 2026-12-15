"use client";

import { useMemo, useState } from "react";
import { FileImage, MagnifyingGlass } from "@phosphor-icons/react";
import { Datum } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { ErrorAccion } from "@/components/ui/Estados";
import { TextArea } from "@/components/ui/Field";
import { Tag } from "@/components/ui/Status";
import { UndoToast } from "@/components/ui/UndoToast";
import { formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { unitLabel } from "@/modules/residential/types";
import { useReceiptFile, useReviewReceipt, useValidatingReceipts, type ReceiptAction } from "@/modules/finance/hooks/useFees";
import type { PaymentMethod, ValidatingReceipt } from "@/modules/finance/types";
import { DIAS_ALERTA } from "./datos";

const dias = (n: number) => (n === 1 ? "1 día" : `${n} días`);
const periodos = (r: ValidatingReceipt) => r.periods.map(nombrePeriodo).join(", ");
const medio: Record<PaymentMethod, string> = { consignment: "Consignación", transfer: "Transferencia", cash: "Efectivo" };

const columnas: Column<ValidatingReceipt>[] = [
  { key: "unidad", header: "Unidad", mobile: "title", render: (r) => unitLabel(r) },
  { key: "estado", header: "Estado", mobile: "status", render: (r) => (r.onHoldForBank ? <Tag tone="aviso">En espera de banco</Tag> : "Por validar") },
  { key: "por", header: "Reportado por", render: (r) => r.reportedByName },
  { key: "cuota", header: "Cuota", render: periodos },
  { key: "fecha", header: "Fecha de pago", render: (r) => fechaCorta(r.paidOn) },
  { key: "monto", header: "Monto", numeric: true, emphasis: true, render: (r) => formatCOP(r.amount) },
  { key: "ref", header: "Referencia", mobile: "hidden", render: (r) => r.reference || "Sin referencia" },
  // Antigüedad: en rojo cuando pasa de DIAS_ALERTA (Supuesto: N = 5).
  {
    key: "antiguedad",
    header: "Sin validar",
    numeric: true,
    render: (r) => (r.daysWaiting > DIAS_ALERTA ? <span className="font-medium text-danger">{dias(r.daysWaiting)}</span> : dias(r.daysWaiting)),
  },
];

/** A5 Comprobantes por validar contra la API (CU-1.02.08). */
export function ComprobantesApi() {
  const listo = useRequireSession();
  const activo = useActiveComplexId();
  const complexId = listo ? activo.id : null;
  const q = useValidatingReceipts(complexId);
  const revisar = useReviewReceipt(complexId);
  const [abiertoId, setAbiertoId] = useState<string | null>(null);
  const [aviso, setAviso] = useState<{ msg: string; id: string } | null>(null);
  const lista = useMemo(() => q.data ?? [], [q.data]);
  const abierto = lista.find((r) => r.id === abiertoId) ?? null;

  /** Ejecuta la acción; devuelve false si falló (el diálogo sigue abierto, E1). */
  const actuar = (a: ReceiptAction, msg: string) =>
    revisar
      .mutateAsync(a)
      .then(() => {
        setAbiertoId(null);
        setAviso({ msg, id: a.id });
        return true;
      })
      .catch(() => false);

  if (q.isError) {
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => q.refetch()}>Reintentar</Button>}>
        No se pudieron cargar los comprobantes. Revisa la conexión e intenta de nuevo.
      </Banner>
    );
  }
  const cargando = !q.data;

  return (
    <>
      <div className="flex flex-col gap-4">
        <DataTable
          pageSize={20}
          caption="Comprobantes por validar"
          columns={columnas}
          rows={lista}
          loading={cargando}
          rowKey={(r) => r.id}
          actions={(r) => (
            <Button size="sm" variant="ghost" icon={MagnifyingGlass} onClick={() => setAbiertoId(r.id)}>
              Revisar <span className="sr-only">{unitLabel(r)}</span>
            </Button>
          )}
          empty={<EmptyState title="No hay comprobantes por validar" description="Cuando un residente suba un comprobante, aparece aquí." />}
        />
        {/* El total va con la lista, debajo de la tabla. */}
        <p className={cargando || lista.length === 0 ? "sr-only" : "type-body-sm text-text-secondary tabular-nums"} aria-live="polite">
          {cargando ? "" : lista.length === 0 ? "No quedan comprobantes por validar." : lista.length === 1 ? "1 comprobante" : `${lista.length} comprobantes`}
        </p>
      </div>
      <Revisar
        key={abiertoId ?? "cerrado"}
        complexId={complexId}
        recibo={abierto}
        onClose={() => setAbiertoId(null)}
        onValidar={(r) => actuar({ id: r.id, kind: "validate" }, `Pago de ${unitLabel(r)} validado.`)}
        onRechazar={(r, reason) => actuar({ id: r.id, kind: "reject", reason }, `Comprobante de ${unitLabel(r)} rechazado.`)}
        onEsperar={(r) => actuar({ id: r.id, kind: "hold" }, `Comprobante de ${unitLabel(r)} en espera de verificar en el banco.`)}
      />
      <UndoToast
        open={Boolean(aviso)}
        message={aviso?.msg ?? ""}
        onClose={() => setAviso(null)}
        onUndo={() => {
          if (aviso) revisar.mutate({ id: aviso.id, kind: "undo" });
          setAviso(null);
        }}
      />
    </>
  );
}

/**
 * Una sola dirección por archivo: el blob queda en caché de la consulta y se reutiliza al volver a abrir.
 * Revocarla al desmontar rompía la imagen al reabrir el diálogo.
 */
const urls = new WeakMap<Blob, string>();
function urlDe(blob: Blob) {
  let u = urls.get(blob);
  if (!u) urls.set(blob, (u = URL.createObjectURL(blob)));
  return u;
}

/** La foto o el PDF que subió el residente; mientras llega, el espacio reservado de la demo. */
function Archivo({ complexId, recibo }: { complexId: string | null; recibo: ValidatingReceipt }) {
  const f = useReceiptFile(complexId, recibo.hasFile ? recibo.id : null);
  const url = f.data ? urlDe(f.data) : null;

  if (url && f.data?.type.startsWith("image/")) {
    // Blob local del comprobante: next/image no aplica.
    // eslint-disable-next-line @next/next/no-img-element
    return <img src={url} alt={`Comprobante de ${unitLabel(recibo)}`} className="max-h-96 w-full rounded-md bg-surface-subtle object-contain" />;
  }
  if (url) return <iframe src={url} title={`Comprobante de ${unitLabel(recibo)}`} className="h-96 w-full rounded-md bg-surface-subtle" />;
  return (
    <div aria-busy={f.isPending && recibo.hasFile} className="flex h-48 flex-col items-center justify-center gap-2 rounded-md bg-surface-subtle text-text-secondary">
      {f.isPending && recibo.hasFile ? (
        <>
          <Skeleton className="h-full w-full" />
          <span className="sr-only">Imagen del comprobante</span>
        </>
      ) : (
        <>
          <FileImage size={32} aria-hidden />
          <span className="type-body-sm">Imagen del comprobante</span>
        </>
      )}
    </div>
  );
}

function Revisar({
  complexId,
  recibo,
  onClose,
  onValidar,
  onRechazar,
  onEsperar,
}: {
  complexId: string | null;
  recibo: ValidatingReceipt | null;
  onClose: () => void;
  onValidar: (r: ValidatingReceipt) => Promise<boolean>;
  onRechazar: (r: ValidatingReceipt, motivo: string) => Promise<boolean>;
  onEsperar: (r: ValidatingReceipt) => Promise<boolean>;
}) {
  const [rechazando, setRechazando] = useState(false);
  const [error, setError] = useState<string>();
  const [fallo, setFallo] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);
  /** Si falla, el diálogo sigue abierto con el error y los datos (E1). */
  const ejecutar = async (que: string, accion: () => Promise<boolean>) => {
    setEnviando(true);
    const ok = await accion();
    setEnviando(false);
    setFallo(ok ? null : que);
  };
  return (
    <Dialog
      footer={
        recibo &&
        (rechazando ? (
          <>
            <Button type="submit" form="form-rechazo" variant="danger" loading={enviando}>
              Rechazar comprobante
            </Button>
            <Button variant="ghost" onClick={() => setRechazando(false)}>
              Cancelar
            </Button>
          </>
        ) : (
          <>
            <Button loading={enviando} onClick={() => ejecutar("validar el pago", () => onValidar(recibo))}>
              Validar pago
            </Button>
            {!recibo.onHoldForBank && (
              <Button variant="secondary" disabled={enviando} onClick={() => ejecutar("dejarlo en espera", () => onEsperar(recibo))}>
                Dejar en espera
              </Button>
            )}
          </>
        ))
      }
      destructive={
        recibo &&
        !rechazando && (
          <Button variant="danger-ghost" disabled={enviando} onClick={() => setRechazando(true)}>
            Rechazar
          </Button>
        )
      }
      open={Boolean(recibo)}
      onOpenChange={(o) => !o && onClose()}
      title={`Comprobante de ${recibo ? unitLabel(recibo) : ""}`}
      description={recibo ? `${recibo.reportedByName}, ${periodos(recibo)}` : undefined}
    >
      {recibo && (
        <>
          <Archivo complexId={complexId} recibo={recibo} />
          <dl className="grid grid-cols-2 gap-4">
            <Datum label="Monto" numeric>{formatCOP(recibo.amount)}</Datum>
            <Datum label="Fecha de pago">{fechaCorta(recibo.paidOn)}</Datum>
            {/* Dato pendiente: el comprobante del residente aún no pide el medio. */}
            {recibo.method && <Datum label="Medio">{medio[recibo.method]}</Datum>}
            <Datum label="Referencia">{recibo.reference || "Sin referencia"}</Datum>
          </dl>
          {recibo.duplicateReference && <Banner tone="warning">Ya hay un pago con esta referencia.</Banner>}
          {recibo.onHoldForBank && <Banner tone="info">En espera de verificar en el banco. Los bloqueos siguen suspendidos.</Banner>}
          {rechazando && (
            <form
              id="form-rechazo"
              noValidate
              className="flex flex-col gap-6"
              onSubmit={(e) => {
                e.preventDefault();
                const motivo = String(new FormData(e.currentTarget).get("motivo")).trim();
                if (!motivo) {
                  setError("Escribe el motivo; el residente lo verá");
                  (e.currentTarget.elements.namedItem("motivo") as HTMLElement).focus();
                  return;
                }
                setError(undefined);
                ejecutar("rechazar el comprobante", () => onRechazar(recibo, motivo));
              }}
            >
              <TextArea label="Motivo del rechazo" name="motivo" maxLength={200} help="Por ejemplo: El monto no coincide con lo recibido" error={error} required autoFocus />
              <p className="type-body-sm text-text-secondary">Al rechazarlo, los bloqueos por mora de la unidad vuelven y el residente recibe un aviso.</p>
            </form>
          )}
          {fallo && <ErrorAccion que={fallo} />}
        </>
      )}
    </Dialog>
  );
}
