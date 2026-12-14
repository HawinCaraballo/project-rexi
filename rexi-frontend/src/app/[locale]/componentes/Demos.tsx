"use client";

import { useCallback, useState } from "react";
import { Plus, Trash } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Calendario } from "@/components/ui/Calendario";
import { ChoiceTile } from "@/components/ui/ChoiceTile";
import { Progreso } from "@/components/ui/Estados";
import { Chulo, CifraQueCambia } from "@/components/ui/Movimiento";
import { Combobox } from "@/components/ui/Combobox";
import { FileField } from "@/components/ui/FileField";
import { Segmented } from "@/components/ui/Segmented";
import { Tabs } from "@/components/ui/Tabs";
import { Filtrar } from "@/components/ui/Filtrar";
import { RowMenu } from "@/components/ui/RowMenu";
import { Car, Motorcycle } from "@phosphor-icons/react";
import { Pagination } from "@/components/ui/Pagination";
import { Button } from "@/components/ui/Button";
import { Switch } from "@/components/ui/Choice";
import { DataTable, EmptyState, ordenar, type Column, type Orden } from "@/components/ui/DataTable";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Field } from "@/components/ui/Field";
import { Status, type PaymentStatus } from "@/components/ui/Status";
import { UndoToast } from "@/components/ui/UndoToast";
import { Toast, type ToastTono } from "@/components/ui/Toast";
import { Sheet, SheetClose } from "@/components/ui/Sheet";
import { formatCOP } from "@/lib/format";

type Row = { unit: string; owner: string; status: PaymentStatus; due: string; balance: number };

// Datos ficticios de ejemplo.
const rows: Row[] = [
  { unit: "1-101", owner: "Ana Pérez", status: "pagado", due: "5 Dic", balance: 0 },
  { unit: "1-102", owner: "Luis Gómez", status: "en-validacion", due: "5 Dic", balance: 320000 },
  { unit: "1-103", owner: "Carlos Díaz", status: "pagado", due: "5 Dic", balance: 0 },
  { unit: "2-504", owner: "Marta Ruiz", status: "en-mora", due: "5 Oct", balance: 960000 },
];

const columns: Column<Row>[] = [
  { key: "unit", header: "Unidad", mobile: "title", render: (r) => r.unit, sortValue: (r) => r.unit },
  { key: "owner", header: "Propietario", render: (r) => r.owner, sortValue: (r) => r.owner },
  { key: "status", header: "Estado", mobile: "status", render: (r) => <Status value={r.status} /> },
  { key: "due", header: "Vence", render: (r) => r.due },
  { key: "balance", header: "Saldo", numeric: true, render: (r) => formatCOP(r.balance), sortValue: (r) => r.balance },
];

export function TableDemo() {
  const [mode, setMode] = useState<"datos" | "cargando" | "vacio">("datos");
  const [orden, setOrden] = useState<Orden>({ key: "unit", dir: "asc" });
  return (
    <div className="flex flex-col gap-4">
      <Segmented
        label="Estado de la tabla"
        value={mode}
        onChange={setMode}
        options={[
          { value: "datos", label: "Con datos" },
          { value: "cargando", label: "Cargando" },
          { value: "vacio", label: "Vacía" },
        ]}
      />
      <DataTable
        caption="Cartera por unidad"
        columns={columns}
        rows={mode === "vacio" ? [] : ordenar(rows, columns, orden)}
        sort={orden}
        onSort={setOrden}
        loading={mode === "cargando"}
        rowKey={(r) => r.unit}
        // Punto 9: la acción principal con borde; con tres o más, las demás van en «⋯». El ícono sale de la acción.
        actions={(r) => (
          <div className="flex items-center gap-2">
            <Button size="sm" variant="secondary">
              Revisar <span className="sr-only">{r.unit}</span>
            </Button>
            <RowMenu
              que={r.unit}
              acciones={[
                { label: "Editar", onSelect: () => {} },
                { label: "Bloquear fechas", onSelect: () => {} },
                { label: "Quitar", onSelect: () => {} },
              ]}
            />
          </div>
        )}
        empty={<EmptyState title="No hay unidades con este filtro" description="Cambia el filtro o importa la base de unidades." action={<Button size="sm" variant="secondary" icon={Plus}>Importar unidades</Button>} />}
      />
    </div>
  );
}

export function SwitchDemo() {
  const [on, setOn] = useState(true);
  const [legal, setLegal] = useState(false);
  return (
    <div className="flex max-w-dialog flex-col gap-2">
      <Switch label="Avisar al residente cuando llega un paquete" checked={on} onChange={setOn} />
      <Switch label="Negar la entrada a visitantes de unidades en mora" help="Se aplica después de 2 cuotas vencidas, con aviso 5 días antes." checked={legal} onChange={setLegal} />
      {legal && <Banner tone="warning">Esta regla tiene efecto legal. Revísala con el reglamento del conjunto antes de activarla.</Banner>}
      <Switch label="Modo sin conexión" checked={false} onChange={() => {}} disabled help="Lo activa la administración del conjunto." />
    </div>
  );
}

export function DialogDemo() {
  const [open, setOpen] = useState(false);
  const [error, setError] = useState<string>();
  return (
    <Dialog
      open={open}
      onOpenChange={(o) => {
        setOpen(o);
        setError(undefined);
      }}
      trigger={<Button variant="danger-outline" icon={Trash}>Anular pago</Button>}
      title="¿Anular el pago de la unidad 1-102?"
      description="El saldo vuelve a $ 320.000 y el residente recibe un aviso. Queda en el historial."
      footer={
        <>
          <Button variant="danger" type="submit" form="demo-anular">
            Anular pago
          </Button>
          <DialogClose asChild>
            <Button variant="secondary">Cancelar</Button>
          </DialogClose>
        </>
      }
    >
      {/* Con un campo obligatorio vacío no cierra: muestra el error y lleva el foco al campo. */}
      <form
        id="demo-anular"
        noValidate
        onSubmit={(e) => {
          e.preventDefault();
          const campo = e.currentTarget.elements.namedItem("motivo") as HTMLInputElement;
          if (!campo.value.trim()) {
            setError("Escribe el motivo.");
            campo.focus();
            return;
          }
          setOpen(false);
        }}
      >
        <Field name="motivo" label="Motivo" required error={error} help="Ej.: El banco rechazó la transferencia." onChange={() => setError(undefined)} />
      </form>
    </Dialog>
  );
}

export function ToastDemo() {
  const [open, setOpen] = useState(false);
  const [log, setLog] = useState("Sin registros.");
  const close = useCallback(() => setOpen(false), []);
  return (
    <div className="flex flex-col items-start gap-4">
      <Button
        variant="secondary"
        onClick={() => {
          setLog("Entrada registrada: DRM556.");
          setOpen(true);
        }}
      >
        Registrar entrada
      </Button>
      <p className="type-body-sm text-text-secondary">{log}</p>
      <UndoToast
        open={open}
        message="Entrada registrada: DRM556."
        onUndo={() => {
          setLog("Registro deshecho.");
          setOpen(false);
        }}
        onClose={close}
      />
    </div>
  );
}

export function ToastTonosDemo() {
  const [tono, setTono] = useState<ToastTono | null>(null);
  const close = useCallback(() => setTono(null), []);
  const textos: Record<ToastTono, string> = {
    exito: "Pago registrado. Te enviamos el recibo.",
    info: "Las cuotas de Enero se generan el 1 de Enero.",
    error: "No pudimos guardar el pago. Revisa tu conexión y vuelve a intentarlo.",
  };
  return (
    <div className="flex flex-wrap gap-2">
      <Button variant="secondary" onClick={() => setTono("exito")}>
        Éxito
      </Button>
      <Button variant="secondary" onClick={() => setTono("info")}>
        Información
      </Button>
      <Button variant="secondary" onClick={() => setTono("error")}>
        Error
      </Button>
      <Toast open={tono !== null} tone={tono ?? "exito"} message={tono ? textos[tono] : ""} onClose={close} />
    </div>
  );
}

export function SheetDemo() {
  return (
    <Sheet
      trigger={<Button variant="secondary">Ver detalle de A-103</Button>}
      title="Unidad A-103"
      description="Torre A, piso 1. Propietaria: Laura Gómez."
      footer={
        <>
          <SheetClose asChild>
            <Button>Registrar pago</Button>
          </SheetClose>
          <SheetClose asChild>
            <Button variant="secondary">Cerrar</Button>
          </SheetClose>
        </>
      }
    >
      <dl className="grid grid-cols-2 gap-x-4 gap-y-3">
        <div className="flex flex-col">
          <dt className="type-caption text-text-tertiary">Cuota de Diciembre</dt>
          <dd className="type-body-sm tabular-nums">$ 285.000</dd>
        </div>
        <div className="flex flex-col">
          <dt className="type-caption text-text-tertiary">Estado</dt>
          <dd className="type-body-sm">Por pagar</dd>
        </div>
        <div className="flex flex-col">
          <dt className="type-caption text-text-tertiary">Parqueadero</dt>
          <dd className="type-body-sm">P-12</dd>
        </div>
        <div className="flex flex-col">
          <dt className="type-caption text-text-tertiary">Vehículos</dt>
          <dd className="type-body-sm">1 aprobado</dd>
        </div>
      </dl>
    </Sheet>
  );
}

export function LoadingDemo() {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      loading={loading}
      onClick={() => {
        setLoading(true);
        setTimeout(() => setLoading(false), 2000);
      }}
    >
      {loading ? "Guardando" : "Guardar cambios"}
    </Button>
  );
}

const unidadesDemo = ["A-101", "A-102", "A-103", "A-104", "A-201", "A-202", "A-203", "A-204", "B-101", "B-102", "B-103", "B-104"].map((u) => ({ value: u, label: u }));

/** Selector con buscador y carga de archivo. */
export function PickersDemo() {
  const [unidad, setUnidad] = useState<string | null>("A-203");
  return (
    <>
      <Combobox label="Unidad" options={unidadesDemo} value={unidad} onChange={setUnidad} help="Más de 10 opciones: Se escribe para filtrar" />
      <FileField label="Comprobante" accept="image/*,application/pdf" help="Foto o PDF" />
    </>
  );
}

/** Selector segmentado para filtros cortos. */
export function SegmentedDemo() {
  const [filtro, setFiltro] = useState<"proximos" | "adentro" | "vencidos">("proximos");
  return (
    <Segmented
      label="Mostrar"
      value={filtro}
      onChange={setFiltro}
      options={[
        { value: "proximos", label: "Próximos" },
        { value: "adentro", label: "Adentro" },
        { value: "vencidos", label: "Vencidos" },
      ]}
    />
  );
}

/** Pestañas: dos o tres vistas de la misma pantalla. */
export function TabsDemo() {
  const [vista, setVista] = useState<"proximas" | "pasadas">("proximas");
  return (
    <Tabs label="Vista" value={vista} onChange={setVista} options={[{ value: "proximas", label: "Próximas" }, { value: "pasadas", label: "Pasadas y canceladas" }]}>
      <p className="type-body text-text-secondary">{vista === "proximas" ? "Aquí van las reservas próximas." : "Aquí van las pasadas y canceladas."}</p>
    </Tabs>
  );
}

/** Filtrar: cuatro o más opciones; al lado, el filtro activo que se quita con «×». */
export function FiltrarDemo() {
  const [mostrar, setMostrar] = useState("proximos");
  return (
    <Filtrar
      grupos={[
        {
          label: "Mostrar",
          options: [
            { value: "proximos", label: "Próximos" },
            { value: "adentro", label: "Adentro" },
            { value: "frecuentes", label: "Frecuentes" },
            { value: "vencidos", label: "Vencidos" },
          ],
          value: mostrar,
          onChange: setMostrar,
          porDefecto: "proximos",
        },
      ]}
    />
  );
}

/** Casilla con ícono: elección de tipo. */
export function ChoiceTileIconoDemo() {
  const [tipo, setTipo] = useState("carro");
  return (
    <fieldset className="flex flex-col gap-2">
      <legend className="mb-2 type-label">Tipo</legend>
      <div className="grid max-w-filter grid-cols-2 gap-2">
        <ChoiceTile name="tipo-demo" value="carro" label="Carro" icon={Car} checked={tipo === "carro"} onChange={() => setTipo("carro")} />
        <ChoiceTile name="tipo-demo" value="moto" label="Moto" icon={Motorcycle} checked={tipo === "moto"} onChange={() => setTipo("moto")} />
      </div>
    </fieldset>
  );
}

/** Casillas de opción única: elegida, libre y deshabilitada. */
export function ChoiceTileDemo() {
  const bloques = [
    { h: "6:00 a 9:00", libre: true },
    { h: "9:00 a 12:00", libre: true },
    { h: "12:00 a 15:00", libre: false },
    { h: "15:00 a 18:00", libre: true },
  ];
  const [hora, setHora] = useState("9:00 a 12:00");
  return (
    <fieldset className="flex flex-col gap-2">
      <legend className="mb-2 type-label">Hora</legend>
      <div className="grid grid-cols-2 gap-2 tablet:grid-cols-4">
        {bloques.map((b) => (
          <ChoiceTile key={b.h} name="hora-demo" value={b.h} checked={hora === b.h} disabled={!b.libre} onChange={() => setHora(b.h)} label={`${b.h}${b.libre ? "" : ", ocupado"}`}>
            <span className="tabular-nums">{b.h}</span>
            {!b.libre && <span className="type-caption">Ocupado</span>}
          </ChoiceTile>
        ))}
      </div>
    </fieldset>
  );
}

// Datos ficticios: reservas por día.
const marcasDemo: Record<string, number> = { "2026-12-05": 1, "2026-12-13": 2, "2026-12-20": 3, "2026-12-24": 1 };

/** Calendario de un mes: días con marca, navegación entre meses con tope. */
export function CalendarioDemo() {
  const [mes, setMes] = useState("2026-12");
  const [dia, setDia] = useState<string | null>("2026-12-13");
  return (
    <Calendario mes={mes} onMes={setMes} dia={dia} onDia={setDia} marcas={marcasDemo} textoMarca={(n) => (n === 1 ? "1 reserva" : `${n} reservas`)} desde="2026-12" hasta="2027-02" />
  );
}

/** Barra de avance de un trabajo largo. */
export function ProgresoDemo() {
  const total = 248;
  const [actual, setActual] = useState(96);
  return (
    <div className="flex flex-col items-start gap-4">
      <div className="w-full">
        <Progreso texto="Enviando recibos" actual={actual} total={total} />
      </div>
      <Button variant="secondary" size="sm" disabled={actual >= total} onClick={() => setActual((a) => Math.min(total, a + 38))}>
        Avanzar
      </Button>
    </div>
  );
}

/** Chulo que se dibuja; se repite al tocar. */
export function ChuloDemo() {
  const [vez, setVez] = useState(0);
  return (
    <div className="flex flex-wrap items-center gap-4">
      <Chulo key={`a${vez}`} className="text-secondary" />
      <Chulo key={`b${vez}`} size={24} className="text-secondary" />
      <Button variant="secondary" size="sm" onClick={() => setVez((v) => v + 1)}>
        Repetir
      </Button>
    </div>
  );
}

/** Cifra que entra con desplazamiento cuando cambia. */
export function CifraDemo() {
  const [saldo, setSaldo] = useState(960000);
  return (
    <div className="flex flex-wrap items-center gap-6">
      <p aria-live="polite" className="type-title-2 tabular-nums">
        <CifraQueCambia valor={formatCOP(saldo)} />
      </p>
      <Button variant="secondary" size="sm" disabled={saldo === 0} onClick={() => setSaldo((s) => Math.max(0, s - 320000))}>
        Registrar pago
      </Button>
    </div>
  );
}

/** Paginación debajo de una tabla que crece. */
export function PaginationDemo() {
  const [page, setPage] = useState(1);
  return (
    <div className="max-w-porteria">
      <Pagination page={page} pageSize={20} total={96} onChange={setPage} label="Páginas de ejemplo" />
    </div>
  );
}
