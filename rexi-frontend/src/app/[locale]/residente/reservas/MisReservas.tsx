"use client";

import { useEffect, useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tabs } from "@/components/ui/Tabs";
import { HOY, MI_UNIDAD, activa, fechaDia, puedeCancelar, reservasIniciales, textoBloque, textoEstadoReserva, venceAprobacion, zonaPorId, type Reserva } from "./datos";
import { iconoDeZona } from "@/components/ui/iconos";

/** Lo que el formulario deja al reservar (en producción, estado de navegación: nada personal en la URL). */
export const CLAVE_RESERVA = "reserva-hecha";

type Vista = "proximas" | "pasadas";
const POR_PAGINA = 20;

function queSigue(r: Reserva): string | undefined {
  const z = zonaPorId(r.zonaId)!;
  if (r.estado === "pendiente") return `El bloque queda apartado. Si la administración no responde antes del ${fechaDia(venceAprobacion(r))}, se cancela sola.`;
  if (r.estado === "rechazada" || r.estado === "cancelada") return r.motivo;
  if (r.dia >= HOY && !puedeCancelar(r)) return `Ya no se puede cancelar: el plazo era ${z.cancelarHasta} horas antes.`;
  return undefined;
}

const columnas: Column<Reserva>[] = [
  { key: "zona", header: "Zona", mobile: "title", iconFor: (r) => iconoDeZona(r.zonaId), render: (r) => zonaPorId(r.zonaId)!.nombre },
  { key: "estado", header: "Estado", mobile: "status", render: (r) => textoEstadoReserva[r.estado] },
  { key: "cuando", header: "Cuándo", render: (r) => `${fechaDia(r.dia)} | ${textoBloque(zonaPorId(r.zonaId)!, r.hora)}` },
  { key: "personas", header: "Personas", render: (r) => r.personas },
  { key: "sigue", header: "Qué sigue", render: (r) => queSigue(r) },
];

export function MisReservas({ estado, hecha }: { estado: string; hecha: boolean }) {
  const [lista, setLista] = useState<Reserva[]>(estado === "vacio" ? [] : reservasIniciales.filter((r) => r.unidadId === MI_UNIDAD));
  const [vista, setVista] = useState<Vista>("proximas");
  const [pag, setPag] = useState(1);
  const [cancelando, setCancelando] = useState<Reserva | null>(null);
  const [trabajando, setTrabajando] = useState(false);
  const [aviso, setAviso] = useState<string | null>(null);

  useEffect(() => {
    if (!hecha) return;
    const dato = sessionStorage.getItem(CLAVE_RESERVA);
    if (!dato) return;
    const r = JSON.parse(dato) as Reserva;
    const t = setTimeout(() => {
      setLista((l) => [r, ...l]);
      setAviso(
        r.estado === "pendiente"
          ? `Solicitud enviada. El bloque queda apartado y te avisamos cuando la administración responda.`
          : `Reserva confirmada: ${zonaPorId(r.zonaId)!.nombre}, ${fechaDia(r.dia)}.`,
      );
    }, 0);
    return () => clearTimeout(t);
  }, [hecha]);

  const filas = lista
    .filter((r) => (vista === "proximas" ? r.dia >= HOY && activa(r) : r.dia < HOY || !activa(r)))
    .toSorted((a, b) => (vista === "proximas" ? a.dia.localeCompare(b.dia) : b.dia.localeCompare(a.dia)));

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/residente/reservas" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar tus reservas.
      </Banner>
    );
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/residente/reservas" />;
  const offline = estado === "sin-conexion";

  return (
    <>
      {offline && <SinConexion />}
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}
      <Tabs
        label="Vista"
        options={[
          { value: "proximas", label: "Próximas" },
          { value: "pasadas", label: "Pasadas y canceladas" },
        ]}
        value={vista}
        onChange={(v) => {
          setVista(v as Vista);
          setPag(1);
        }}
      >
      <DataTable layout="cards"
        caption={vista === "proximas" ? "Mis próximas reservas" : "Mis reservas pasadas y canceladas"}
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(r) => r.id}
        loading={estado === "cargando"}
        actions={(r) =>
          vista === "proximas" && puedeCancelar(r) && !offline ? (
            <Button size="sm" variant="ghost" onClick={() => setCancelando(r)}>
              Cancelar <span className="sr-only">la reserva de {zonaPorId(r.zonaId)!.nombre}</span>
            </Button>
          ) : null
        }
        empty={
          vista === "proximas" ? (
            <EmptyState title="No tienes reservas próximas" description="Con «Reservar» apartas el salón social, la zona BBQ o la cancha." />
          ) : (
            <EmptyState title="Aún no hay reservas pasadas" />
          )
        }
      />

      <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={setPag} label="Páginas de reservas" />

      <Dialog
        open={cancelando !== null}
        onOpenChange={(o) => !o && setCancelando(null)}
        title={`¿Cancelar la reserva de ${cancelando ? zonaPorId(cancelando.zonaId)!.nombre : ""}?`}
        description={cancelando ? `${fechaDia(cancelando.dia)} | ${textoBloque(zonaPorId(cancelando.zonaId)!, cancelando.hora)}. El bloque queda libre para otros.` : undefined}
        footer={
          <>
            <Button variant="danger" loading={trabajando} onClick={() => {
              setTrabajando(true);
              setTimeout(() => {
                setLista((l) => l.map((x) => (x.id === cancelando!.id ? { ...x, estado: "cancelada", motivo: "Cancelaste la reserva" } : x)));
                setAviso(`Reserva cancelada. El bloque quedó libre.`);
                setTrabajando(false);
                setCancelando(null);
              }, 800);
            }}>
              Cancelar reserva
            </Button>
            <Button variant="ghost" onClick={() => setCancelando(null)}>
              Mantenerla
            </Button>
          </>
        }
      />
      </Tabs>
    </>
  );
}
