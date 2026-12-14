"use client";

import { Combobox } from "@/components/ui/Combobox";
import { useState } from "react";

import { Banner } from "@/components/ui/Banner";
import { Calendario } from "@/components/ui/Calendario";
import { sumarMes } from "@/components/ui/Fecha";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Radio } from "@/components/ui/Choice";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { Tag } from "@/components/ui/Status";
import { FieldNote, TextArea } from "@/components/ui/Field";
import { Tabs } from "@/components/ui/Tabs";
import { UndoToast } from "@/components/ui/UndoToast";
import { useSalida } from "@/components/ui/Movimiento";
import { residentePrincipal } from "@/data";
import { HOY, activa, fechaDia, reservasIniciales, textoBloque, textoEstadoReserva, textoHora, venceAprobacion, zonaPorId, zonas, type Reserva } from "../../residente/reservas/datos";
import { iconoDeZona } from "@/components/ui/iconos";

/** Supuesto: una pendiente que empieza mañana a las 14:00 y se cancela sola hoy a esa hora si nadie responde (F7, B04). */
const porCancelarse: Reserva = {
  id: "res-adm-1",
  zonaId: "salon",
  unidadId: "B-401",
  quien: residentePrincipal("B-401").nombre,
  dia: "2026-12-12",
  hora: 14,
  personas: 20,
  nota: "Reunión familiar",
  estado: "pendiente",
  creada: "2026-12-08T19:30:00-05:00",
};

type Vista = "pendientes" | "calendario";
const motivos = ["La zona está en mantenimiento esa fecha", "Supera la capacidad de la zona", "El reglamento no permite ese uso"];

const quien = (r: Reserva) => `${r.unidadId} | ${r.quien.split(" ").slice(0, 2).join(" ")}`;

export function Reservas({ estado }: { estado: string }) {
  const [lista, setLista] = useState<Reserva[]>(estado === "vacio" ? [] : [...reservasIniciales, porCancelarse]);
  const [vista, setVista] = useState<Vista>("pendientes");
  const [zona, setZona] = useState("todas");
  const [mes, setMes] = useState(HOY.slice(0, 7));
  const [dia, setDia] = useState<string>(HOY);
  const [cancelando, setCancelando] = useState<Reserva | null>(null);
  const [errCancelar, setErrCancelar] = useState<string>();
  const [rechazando, setRechazando] = useState<Reserva | null>(null);
  const [motivo, setMotivo] = useState<string | null>(null);
  const [errMotivo, setErrMotivo] = useState<string>();
  const [aviso, setAviso] = useState<{ msg: string; deshacer?: () => void } | null>(null);
  /** E1: la acción falló. El diálogo sigue abierto y lo escrito se conserva. */
  const [falla, setFalla] = useState<{ que: string; dialogo: boolean } | null>(null);
  const falla1 = estado === "error-accion";
  const { saliendo, sacar, cancelar } = useSalida();

  const pendientes = lista.filter((r) => r.estado === "pendiente" && r.dia >= HOY).toSorted((a, b) => a.dia.localeCompare(b.dia));
  const visibles = lista.filter((r) => activa(r) && (zona === "todas" || r.zonaId === zona));
  const marcas = visibles.reduce<Record<string, number>>((m, r) => ({ ...m, [r.dia]: (m[r.dia] ?? 0) + 1 }), {});
  const delDia = visibles.filter((r) => r.dia === dia).toSorted((a, b) => a.hora - b.hora);

  /** Devuelve false si falló (escenario E1). */
  function resolver(r: Reserva, cambios: Partial<Reserva>, msg: string, que: string, dialogo: boolean): boolean {
    if (falla1) {
      setFalla({ que: `${que} la reserva de ${r.unidadId}`, dialogo });
      return false;
    }
    setFalla(null);
    const antes = lista;
    const aplicar = () => setLista((l) => l.map((x) => (x.id === r.id ? { ...x, ...cambios } : x)));
    // K5: aprobar o rechazar saca la fila de «Por aprobar» con su salida; cancelar (calendario) cambia directo.
    if (cambios.estado === "confirmada" || cambios.estado === "rechazada") sacar(r.id, aplicar);
    else aplicar();
    setAviso({ msg, deshacer: () => setLista(antes) });
    return true;
  }

  const columnasPendientes: Column<Reserva>[] = [
    { key: "zona", header: "Zona", mobile: "title", iconFor: (r) => iconoDeZona(r.zonaId), render: (r) => zonaPorId(r.zonaId)!.nombre },
    {
      key: "vence",
      header: "Responde antes del",
      mobile: "status",
      // Menos de 24 h para cancelarse sola: el único caso con color.
      render: (r) => (venceAprobacion(r) === HOY ? <Tag tone="aviso">{`Se cancela sola hoy a las ${textoHora(r.hora)}`}</Tag> : fechaDia(venceAprobacion(r))),
    },
    { key: "cuando", header: "Cuándo", render: (r) => `${fechaDia(r.dia)} | ${textoBloque(zonaPorId(r.zonaId)!, r.hora)}` },
    { key: "quien", header: "Unidad", render: quien },
    { key: "personas", header: "Personas", numeric: true, render: (r) => r.personas },
    { key: "motivo", header: "Motivo", render: (r) => r.nota ?? "" },
  ];
  const columnasCalendario: Column<Reserva>[] = [
    { key: "cuando", header: "Hora", mobile: "title", render: (r) => textoBloque(zonaPorId(r.zonaId)!, r.hora) },
    { key: "estado", header: "Estado", mobile: "status", render: (r) => textoEstadoReserva[r.estado] },
    { key: "zona", header: "Zona", iconFor: (r) => iconoDeZona(r.zonaId), render: (r) => zonaPorId(r.zonaId)!.nombre },
    { key: "quien", header: "Unidad", render: quien },
    { key: "personas", header: "Personas", numeric: true, render: (r) => r.personas },
  ];

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/administradora/reservas" />;

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/reservas" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar las reservas.
      </Banner>
    );

  return (
    <>
      <Tabs
        label="Vista"
        options={[
          { value: "pendientes", label: "Por aprobar" },
          { value: "calendario", label: "Calendario" },
        ]}
        value={vista}
        onChange={(v) => setVista(v as Vista)}
      >
      {falla && !falla.dialogo && <ErrorAccion que={falla.que} />}
      {vista === "pendientes" ? (
        <DataTable pageSize={20}
          caption="Reservas por aprobar"
          columns={columnasPendientes}
          rows={pendientes}
          rowKey={(r) => r.id}
          saliendo={saliendo}
          loading={estado === "cargando"}
          actions={(r) => (
            <div className="flex flex-wrap gap-2">
              <Button size="sm" variant="secondary" onClick={() => resolver(r, { estado: "confirmada" }, `Reserva de ${r.unidadId} aprobada. Le avisaremos al residente.`, "aprobar", false)}>
                Aprobar <span className="sr-only">la reserva de {r.unidadId}</span>
              </Button>
              <Button size="sm" variant="ghost" onClick={() => {
                setMotivo(null);
                setErrMotivo(undefined);
                setRechazando(r);
              }}>
                Rechazar <span className="sr-only">la reserva de {r.unidadId}</span>
              </Button>
            </div>
          )}
          empty={<EmptyState title="Nada por aprobar" description="Las reservas de zonas que requieren aprobación llegan aquí." />}
        />
      ) : (
        <div className="flex flex-col gap-6">
          <Combobox
            label="Zona"
            className="tablet:w-filter"
            value={zona}
            onChange={setZona}
            options={[{ value: "todas", label: "Todas" }, ...zonas.map((z) => ({ value: z.id, label: z.nombre }))]}
          />
          <div className="flex flex-col gap-6 desktop:grid desktop:grid-cols-[minmax(24rem,2fr)_minmax(0,3fr)] desktop:items-start">
            <Calendario
              mes={mes}
              onMes={setMes}
              dia={dia}
              onDia={setDia}
              marcas={marcas}
              textoMarca={(n) => (n === 1 ? "1 reserva" : `${n} reservas`)}
              desde={HOY.slice(0, 7)}
              hasta={sumarMes(HOY.slice(0, 7), 5)}
            />
            <section aria-labelledby="reservas-dia" className="flex min-w-0 flex-col gap-4">
              <h3 id="reservas-dia" className="type-title-3">
                {fechaDia(dia)}
              </h3>
              <DataTable pageSize={20}
                caption={`Reservas del ${fechaDia(dia)}`}
                columns={columnasCalendario}
                rows={delDia}
                rowKey={(r) => r.id}
                loading={estado === "cargando"}
                actions={(r) =>
                  r.dia >= HOY ? (
                    <Button size="sm" variant="ghost" onClick={() => {
                      setErrCancelar(undefined);
                      setCancelando(r);
                    }}>
                      Cancelar <span className="sr-only">la reserva de {r.unidadId}</span>
                    </Button>
                  ) : null
                }
                empty={<EmptyState title="Ese día no hay reservas" description="Los días con reservas muestran cuántas tienen." />}
              />
            </section>
          </div>
        </div>
      )}

      <Dialog
        open={cancelando !== null}
        onOpenChange={(o) => {
          if (!o) setCancelando(null);
          setFalla(null);
        }}
        title={`¿Cancelar la reserva de ${cancelando?.unidadId ?? ""}?`}
        description={cancelando ? `${zonaPorId(cancelando.zonaId)!.nombre}, ${fechaDia(cancelando.dia)} | ${textoBloque(zonaPorId(cancelando.zonaId)!, cancelando.hora)}. El bloque queda libre y le enviamos el motivo al residente.` : undefined}
        footer={
          <>
            <Button variant="danger" onClick={() => {
              const el = document.querySelector<HTMLTextAreaElement>("#motivo-cancelar");
              const texto = el?.value.trim();
              if (!texto) {
                setErrCancelar("Escribe el motivo. Lo ve el residente.");
                el?.focus();
                return;
              }
              if (resolver(cancelando!, { estado: "cancelada", motivo: `Cancelada por la administración: ${texto.charAt(0).toUpperCase()}${texto.slice(1)}` }, `Reserva de ${cancelando!.unidadId} cancelada. Le avisaremos al residente.`, "cancelar", true))
                setCancelando(null);
            }}>
              Cancelar reserva
            </Button>
            <Button variant="ghost" onClick={() => {
              setCancelando(null);
              setFalla(null);
            }}>
              Mantenerla
            </Button>
          </>
        }
      >
        {falla?.dialogo && cancelando && <ErrorAccion que={falla.que} />}
        <TextArea id="motivo-cancelar" label="Motivo" rows={2} maxLength={300} error={errCancelar} required onChange={() => setErrCancelar(undefined)} />
      </Dialog>

      <Dialog
        open={rechazando !== null}
        onOpenChange={(o) => {
          if (!o) setRechazando(null);
          setFalla(null);
        }}
        title={`¿Rechazar la reserva de ${rechazando?.unidadId ?? ""}?`}
        description="El bloque queda libre y le enviamos el motivo al residente."
        footer={
          <>
            <Button variant="danger" onClick={() => {
              const el = document.querySelector<HTMLTextAreaElement>("#otro-motivo");
              const texto = motivo === "otro" ? el?.value.trim() : motivo;
              if (!texto) {
                setErrMotivo(motivo === "otro" ? "Escribe el motivo" : "Elige el motivo");
                (motivo === "otro" ? el : document.querySelector<HTMLInputElement>("input[name=motivo]"))?.focus();
                return;
              }
              if (resolver(rechazando!, { estado: "rechazada", motivo: texto }, `Reserva de ${rechazando!.unidadId} rechazada. Le avisaremos al residente.`, "rechazar", true)) setRechazando(null);
            }}>
              Rechazar
            </Button>
            <Button variant="ghost" onClick={() => {
              setRechazando(null);
              setFalla(null);
            }}>
              Cancelar
            </Button>
          </>
        }
      >
        {falla?.dialogo && rechazando && <ErrorAccion que={falla.que} />}
        <fieldset className="flex flex-col" aria-describedby={errMotivo ? "motivo-error" : undefined}>
          <legend className="mb-2 type-label">Motivo</legend>
          {[...motivos, "otro"].map((m) => (
            <Radio key={m} name="motivo" value={m} label={m === "otro" ? "Otro" : m} checked={motivo === m} onChange={() => {
              setMotivo(m);
              setErrMotivo(undefined);
            }} />
          ))}
        </fieldset>
        {motivo === "otro" ? <TextArea id="otro-motivo" label="Escribe el motivo" rows={2} error={errMotivo} /> : <FieldNote id="motivo-error" error={errMotivo} />}
      </Dialog>

      <UndoToast
        open={aviso !== null}
        message={aviso?.msg ?? ""}
        onClose={() => setAviso(null)}
        onUndo={
          aviso?.deshacer
            ? () => {
                cancelar();
                aviso.deshacer?.();
                setAviso(null);
              }
            : undefined
        }
      />
      </Tabs>
    </>
  );
}

