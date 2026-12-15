"use client";

import { Datum } from "@/app/_wireframes/Shell";
import { useMemo, useState } from "react";
import { FileImage, MagnifyingGlass } from "@phosphor-icons/react";
import { cuotas, residentes, type Pago } from "@/data";
import { actualizarDemo, useDemo } from "@/lib/demo/store";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { Tag } from "@/components/ui/Status";
import { Dialog } from "@/components/ui/Dialog";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { TextArea } from "@/components/ui/Field";
import { UndoToast } from "@/components/ui/UndoToast";
import { useSalida } from "@/components/ui/Movimiento";
import { formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { atrasado, diasSinValidar, muchosComprobantes } from "./datos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { ComprobantesApi } from "./ComprobantesApi";

const nombre = (id?: string) => residentes.find((r) => r.id === id)?.nombre ?? "Sin nombre";
const periodos = (p: Pago) => p.cuotaIds.map((id) => nombrePeriodo(cuotas.find((c) => c.id === id)!.periodo)).join(", ");
/** F2 · caso borde: misma referencia que un pago ya aplicado. */
const duplicado = (p: Pago, pagos: Pago[]) => pagos.some((o) => o.id !== p.id && o.estado === "aplicado" && o.referencia === p.referencia);

const PATH = "/administradora/cuotas/comprobantes";
const dias = (n: number) => (n === 1 ? "1 día" : `${n} días`);

/** `banco`: ids marcados «En espera de verificar en el banco»; siguen en la lista con su etiqueta. */
const columnas = (banco: Set<string>): Column<Pago>[] => [
  { key: "unidad", header: "Unidad", mobile: "title", render: (p) => p.unidadId },
  {
    key: "estado",
    header: "Estado",
    mobile: "status",
    render: (p) => (banco.has(p.id) ? <Tag tone="aviso">En espera de banco</Tag> : "Por validar"),
  },
  { key: "por", header: "Reportado por", render: (p) => nombre(p.reportadoPor) },
  { key: "cuota", header: "Cuota", render: periodos },
  { key: "fecha", header: "Fecha de pago", render: (p) => fechaCorta(p.fecha) },
  { key: "monto", header: "Monto", numeric: true, emphasis: true, render: (p) => formatCOP(p.monto) },
  { key: "ref", header: "Referencia", mobile: "hidden", render: (p) => p.referencia },
  // Antigüedad: en rojo cuando pasa de DIAS_ALERTA (Supuesto: N = 5).
  { key: "antiguedad", header: "Sin validar", numeric: true, render: (p) => (atrasado(p) ? <span className="font-medium text-danger">{dias(diasSinValidar(p))}</span> : dias(diasSinValidar(p))) },
];

/** Con API, los comprobantes en validación del conjunto activo; sin ella, la demo con sus estados. */
export function Comprobantes(props: { estado: string }) {
  return USE_DEMO_DATA ? <ComprobantesDemo {...props} /> : <ComprobantesApi />;
}

function ComprobantesDemo({ estado }: { estado: string }) {
  // Almacén de la demo: los comprobantes salen de `pagos`; validar o rechazar escribe ahí y lo ven el residente y el estado de cuenta.
  // En «Sin datos» la lista queda vacía.
  const demo = useDemo();
  const usarDemo = estado !== "vacio" && estado !== "muchos";
  const [local, setLocal] = useState<Pago[]>(() => (estado === "muchos" ? muchosComprobantes() : []));
  const todos = usarDemo ? demo.pagos : local;
  const lista = useMemo(() => todos.filter((p) => p.estado === "en_validacion"), [todos]);
  const cambiar = (id: string, cambio: Partial<Pago>) => {
    const f = (l: Pago[]) => l.map((p) => (p.id === id ? { ...p, ...cambio } : p));
    if (usarDemo) actualizarDemo((d) => ({ ...d, pagos: f(d.pagos) }));
    else setLocal(f);
  };
  const [abierto, setAbierto] = useState<Pago | null>(null);
  const [aviso, setAviso] = useState<{ msg: string; pago: Pago; banco?: boolean } | null>(null);
  const [banco, setBanco] = useState<Set<string>>(new Set());
  // E1: con «Error al ejecutar», el primer intento falla y el diálogo no se cierra.
  const [fallar, setFallar] = useState(estado === "error-accion");
  const { saliendo, sacar, cancelar } = useSalida();

  function resolver(p: Pago, msg: string, cambio: Partial<Pago>) {
    // K5: la fila se apaga y cierra su alto antes de salir de la lista.
    sacar(p.id, () => cambiar(p.id, cambio));
    setAbierto(null);
    setAviso({ msg, pago: p });
  }

  function esperar(p: Pago) {
    setBanco((b) => new Set(b).add(p.id));
    setAbierto(null);
    setAviso({ msg: `Comprobante de ${p.unidadId} en espera de verificar en el banco.`, pago: p, banco: true });
  }

  /** Simula el servidor: devuelve false si la acción falló (E1). */
  function intentar(): boolean {
    if (!fallar) return true;
    setFallar(false);
    return false;
  }

  if (estado === "error") {
    return <Banner tone="error" action={<ButtonLink href={PATH} size="sm" variant="secondary">Reintentar</ButtonLink>}>No se pudieron cargar los comprobantes. Revisa la conexión e intenta de nuevo.</Banner>;
  }
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={PATH} />;

  return (
    <>
      <div className="flex flex-col gap-4">
        <DataTable pageSize={20}
          caption="Comprobantes por validar"
          columns={columnas(banco)}
          rows={lista}
          loading={estado === "cargando"}
          rowKey={(p) => p.id}
          saliendo={saliendo}
          actions={(p) => (
            <Button size="sm" variant="ghost" icon={MagnifyingGlass} onClick={() => setAbierto(p)}>
              Revisar <span className="sr-only">{p.unidadId}</span>
            </Button>
          )}
          empty={<EmptyState title="No hay comprobantes por validar" description="Cuando un residente suba un comprobante, aparece aquí." />}
        />
        {/* El total va con la lista, debajo de la tabla. */}
        <p className={estado === "cargando" || lista.length === 0 ? "sr-only" : "type-body-sm text-text-secondary tabular-nums"} aria-live="polite">
          {estado === "cargando" ? "" : lista.length === 0 ? "No quedan comprobantes por validar." : lista.length === 1 ? "1 comprobante" : `${lista.length} comprobantes`}
        </p>
      </div>
      <Revisar
        pago={abierto}
        enEspera={abierto ? banco.has(abierto.id) : false}
        intentar={intentar}
        onClose={() => setAbierto(null)}
        duplicado={abierto ? duplicado(abierto, todos) : false}
        onValidar={(p) => resolver(p, `Pago de ${p.unidadId} validado.`, { estado: "aplicado" })}
        onRechazar={(p, motivo) => resolver(p, `Comprobante de ${p.unidadId} rechazado.`, { estado: "rechazado", motivo })}
        onEsperar={esperar}
      />
      <UndoToast
        open={Boolean(aviso)}
        message={aviso?.msg ?? ""}
        onClose={() => setAviso(null)}
        onUndo={() => {
          cancelar();
          if (aviso?.banco)
            setBanco((b) => {
              const n = new Set(b);
              n.delete(aviso.pago.id);
              return n;
            });
          else if (aviso) cambiar(aviso.pago.id, { estado: "en_validacion", motivo: undefined });
          setAviso(null);
        }}
      />
    </>
  );
}

function Revisar({
  pago,
  enEspera,
  duplicado,
  intentar,
  onClose,
  onValidar,
  onRechazar,
  onEsperar,
}: {
  pago: Pago | null;
  enEspera: boolean;
  duplicado: boolean;
  intentar: () => boolean;
  onClose: () => void;
  onValidar: (p: Pago) => void;
  onRechazar: (p: Pago, motivo: string) => void;
  onEsperar: (p: Pago) => void;
}) {
  const [rechazando, setRechazando] = useState(false);
  const [error, setError] = useState<string>();
  const [fallo, setFallo] = useState<string | null>(null);
  const cerrar = () => {
    setRechazando(false);
    setError(undefined);
    setFallo(null);
    onClose();
  };
  /** Ejecuta la acción; si falla, el diálogo sigue abierto con el error y los datos (E1). */
  const ejecutar = (que: string, accion: () => void) => {
    if (!intentar()) return setFallo(que);
    setFallo(null);
    accion();
  };
  return (
    <Dialog
      footer={
        pago &&
        (rechazando ? (
          <>
            <Button type="submit" form="form-rechazo" variant="danger">
              Rechazar comprobante
            </Button>
            <Button variant="ghost" onClick={() => setRechazando(false)}>
              Cancelar
            </Button>
          </>
        ) : (
          <>
            <Button onClick={() => ejecutar("validar el pago", () => onValidar(pago))}>Validar pago</Button>
            {!enEspera && (
              <Button variant="secondary" onClick={() => ejecutar("dejarlo en espera", () => onEsperar(pago))}>
                Dejar en espera
              </Button>
            )}
          </>
        ))
      }
      destructive={
        pago && !rechazando && (
          <Button variant="danger-ghost" onClick={() => setRechazando(true)}>
            Rechazar
          </Button>
        )
      }
      open={Boolean(pago)}
      onOpenChange={(o) => !o && cerrar()} title={`Comprobante de ${pago?.unidadId ?? ""}`} description={pago ? `${nombre(pago.reportadoPor)}, ${periodos(pago)}` : undefined}>
      {pago && (
        <>
          {/* Wireframe: aquí va la foto o el PDF que subió el residente. */}
          <div className="flex h-48 flex-col items-center justify-center gap-2 rounded-md bg-surface-subtle text-text-secondary">
            <FileImage size={32} aria-hidden />
            <span className="type-body-sm">Imagen del comprobante</span>
          </div>
          <dl className="grid grid-cols-2 gap-4">
            <Datum label="Monto" numeric>{formatCOP(pago.monto)}</Datum>
            <Datum label="Fecha de pago">{fechaCorta(pago.fecha)}</Datum>
            <Datum label="Medio">{pago.medio === "transferencia" ? "Transferencia" : pago.medio === "consignacion" ? "Consignación" : "Efectivo"}</Datum>
            <Datum label="Referencia">{pago.referencia}</Datum>
          </dl>
          {duplicado && <Banner tone="warning">Ya hay un pago con esta referencia.</Banner>}
          {/* Supuesto: mientras espera la verificación del banco, el comprobante sigue en validación y los bloqueos siguen suspendidos (H04). */}
          {enEspera && <Banner tone="info">En espera de verificar en el banco. Los bloqueos siguen suspendidos.</Banner>}
          {rechazando ? (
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
                ejecutar("rechazar el comprobante", () => {
                  setRechazando(false);
                  onRechazar(pago, motivo);
                });
              }}
            >
              <TextArea label="Motivo del rechazo" name="motivo" maxLength={200} help="Por ejemplo: El monto no coincide con lo recibido" error={error} required autoFocus />
              <p className="type-body-sm text-text-secondary">Al rechazarlo, los bloqueos por mora de la unidad vuelven y el residente recibe un aviso.</p>
            </form>
          ) : null}
          {fallo && <ErrorAccion que={fallo} />}
        </>
      )}
    </Dialog>
  );
}

