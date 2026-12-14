"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Field } from "@/components/ui/Field";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { UndoToast } from "@/components/ui/UndoToast";
import { HOY, activa, fechaDia, mantenimiento, reservasIniciales, textoCerrado, textoHora, zonaPorId, zonas, type Bloqueo, type Zona } from "../../residente/reservas/datos";
import { iconoDeZona } from "@/components/ui/iconos";

const columnas: Column<Zona>[] = [
  { key: "nombre", header: "Zona", mobile: "title", iconFor: (z) => iconoDeZona(z.id), render: (z) => z.nombre },
  { key: "aprobacion", header: "Reserva", render: (z) => (z.requiereAprobacion ? "Con aprobación" : "Al instante") },
  { key: "horario", header: "Horario", render: (z) => [`${textoHora(z.abre)} a ${textoHora(z.cierra)}`, textoCerrado(z)].filter(Boolean).join(" | ") },
  { key: "capacidad", header: "Capacidad", render: (z) => `${z.capacidad} personas` },
  { key: "reglas", header: "Reglas", render: (z) => `${z.antelacion === 0 ? "El mismo día" : `${z.antelacion} ${z.antelacion === 1 ? "día" : "días"} antes`} | Máximo ${z.maximoMes} al mes` },
];

const textoFechas = (b: Bloqueo) => (b.desde === b.hasta ? fechaDia(b.desde) : `${fechaDia(b.desde)} al ${fechaDia(b.hasta)}`);

const columnasBloqueo: Column<Bloqueo>[] = [
  { key: "zona", header: "Zona", mobile: "title", iconFor: (b) => iconoDeZona(b.zonaId), render: (b) => zonaPorId(b.zonaId)!.nombre },
  { key: "fechas", header: "Fechas", render: textoFechas },
  { key: "motivo", header: "Motivo", render: (b) => b.motivo },
];

export function Zonas({ estado, guardada }: { estado: string; guardada: boolean }) {
  const [bloqueos, setBloqueos] = useState<Bloqueo[]>(estado === "vacio" ? [] : mantenimiento);
  const [bloqueando, setBloqueando] = useState<Zona | null>(null);
  const [desde, setDesde] = useState("");
  const [err, setErr] = useState<{ desde?: string; hasta?: string; motivo?: string }>({});
  const [afectadas, setAfectadas] = useState<number | null>(null);
  const [aviso, setAviso] = useState(guardada ? "Cambios guardados. Aplican a las reservas nuevas." : "");
  const [toast, setToast] = useState<{ msg: string; deshacer: () => void } | null>(null);
  /** E1: la acción falló. En el diálogo, lo escrito se conserva. */
  const [falla, setFalla] = useState<"bloquear" | "quitar" | null>(null);
  const falla1 = estado === "error-accion";

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/administradora/zonas" />;

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/zonas" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar las zonas comunes.
      </Banner>
    );

  function bloquear(form: HTMLFormElement) {
    const d = new FormData(form);
    const hasta = String(d.get("hasta") ?? "") || desde;
    const motivo = String(d.get("motivo") ?? "").trim();
    const next = {
      desde: !desde ? "Elige la fecha" : desde < HOY ? "Elige hoy o una fecha futura" : undefined,
      hasta: desde && hasta < desde ? "Debe ser igual o después de «Desde»" : undefined,
      motivo: motivo ? undefined : "Escribe el motivo. Lo ven los residentes",
    };
    setErr(next);
    const primero = (["desde", "hasta", "motivo"] as const).find((k) => next[k]);
    if (primero) {
      (form.elements.namedItem(primero) as HTMLElement).focus();
      return;
    }
    const n = reservasIniciales.filter((r) => r.zonaId === bloqueando!.id && activa(r) && r.dia >= desde && r.dia <= hasta).length;
    if (afectadas === null && n > 0) {
      setAfectadas(n);
      return;
    }
    if (falla1) return setFalla("bloquear");
    setFalla(null);
    const nuevo: Bloqueo = { id: `blq-${bloqueos.length + 2}`, zonaId: bloqueando!.id, desde, hasta, motivo };
    setBloqueos((l) => [...l, nuevo].toSorted((a, b) => a.desde.localeCompare(b.desde)));
    setAviso(`${bloqueando!.nombre} bloqueada: ${textoFechas(nuevo)}.${n ? ` Cancelamos ${n === 1 ? "1 reserva" : `${n} reservas`} y les avisamos con el motivo.` : ""}`);
    setBloqueando(null);
  }

  return (
    <>
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}
      <DataTable
        caption="Zonas comunes"
        columns={columnas}
        rows={estado === "vacio" ? [] : zonas}
        rowKey={(z) => z.id}
        loading={estado === "cargando"}
        rowHref={(z) => `/administradora/zonas/editar?id=${z.id}`}
        actions={(z) => (
          <div className="flex flex-wrap gap-2">
            <ButtonLink href={`/administradora/zonas/editar?id=${z.id}`} size="sm" variant="ghost">
              Editar <span className="sr-only">{z.nombre}</span>
            </ButtonLink>
            <Button size="sm" variant="ghost" onClick={() => {
              setErr({});
              setDesde("");
              setAfectadas(null);
              setBloqueando(z);
            }}>
              Bloquear fechas <span className="sr-only">de {z.nombre}</span>
            </Button>
          </div>
        )}
        empty={<EmptyState title="Aún no hay zonas comunes" description="Con «Agregar zona» creas las que se reservan, como el salón social o la zona BBQ." />}
      />

      {estado !== "vacio" && (
        <section aria-labelledby="bloqueos" className="flex flex-col gap-4">
          <h2 id="bloqueos" className="type-title-3">
            Fechas bloqueadas
          </h2>
          {falla === "quitar" && <ErrorAccion que="quitar el bloqueo" />}
          <DataTable
            caption="Fechas bloqueadas"
            columns={columnasBloqueo}
            rows={bloqueos.filter((b) => b.hasta >= HOY)}
            rowKey={(b) => b.id}
            loading={estado === "cargando"}
            actions={(b) => (
              <Button size="sm" variant="ghost" onClick={() => {
                if (falla1) return setFalla("quitar");
                setFalla(null);
                const antes = bloqueos;
                setBloqueos((l) => l.filter((x) => x.id !== b.id));
                setToast({ msg: `Bloqueo quitado. ${zonaPorId(b.zonaId)!.nombre} se puede reservar ese día`, deshacer: () => setBloqueos(antes) });
              }}>
                Quitar <span className="sr-only">el bloqueo del {textoFechas(b)}</span>
              </Button>
            )}
            empty={<EmptyState title="No hay fechas bloqueadas" />}
          />
        </section>
      )}

      <Dialog
        open={bloqueando !== null}
        onOpenChange={(o) => {
          if (!o) setBloqueando(null);
          setFalla(null);
        }}
        title={`Bloquear fechas de ${bloqueando?.nombre ?? ""}`}
        description="Por mantenimiento o un evento del conjunto. Nadie puede reservar esos días."
        footer={
          <>
            <Button type="submit" form="bloquear" variant={afectadas ? "danger" : "primary"}>
              {afectadas ? `Bloquear y cancelar ${afectadas === 1 ? "1 reserva" : `${afectadas} reservas`}` : "Bloquear"}
            </Button>
            <Button variant="ghost" onClick={() => {
              setBloqueando(null);
              setFalla(null);
            }}>
              Cancelar
            </Button>
          </>
        }
      >
        <form
          id="bloquear"
          noValidate
          className="flex flex-col gap-6"
          onSubmit={(e) => {
            e.preventDefault();
            bloquear(e.currentTarget);
          }}
          onChange={() => setAfectadas(null)}
        >
          {falla === "bloquear" && <ErrorAccion que="bloquear las fechas" />}
          <div className="grid gap-6 tablet:grid-cols-2">
            <Field label="Desde" name="desde" type="date" min={HOY} value={desde} onChange={(e) => setDesde(e.target.value)} error={err.desde} required />
            <Field label="Hasta" name="hasta" type="date" min={desde || HOY} help="Vacío si es un solo día" error={err.hasta} />
          </div>
          <Field label="Motivo" name="motivo" help="Como «Pintura del salón»" error={err.motivo} required />
          {afectadas !== null && (
            <Banner tone="warning">
              Hay {afectadas === 1 ? "1 reserva" : `${afectadas} reservas`} en esas fechas. Se cancelan y les avisamos a los residentes con el motivo.
            </Banner>
          )}
        </form>
      </Dialog>

      <UndoToast
        open={toast !== null}
        message={toast?.msg ?? ""}
        onClose={() => setToast(null)}
        onUndo={() => {
          toast?.deshacer();
          setToast(null);
        }}
      />
    </>
  );
}
