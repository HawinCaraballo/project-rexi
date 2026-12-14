"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tabs } from "@/components/ui/Tabs";
import { Tag } from "@/components/ui/Status";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { PIN_TEMPORAL, textoEstadoVigilante, turnos, vigilantePorId, vigilantes, type Turno, type Vigilante } from "./datos";

type Vista = "vigilantes" | "turnos";

const POR_PAGINA = 20;

const cuando = (iso: string) => `${fechaCorta(iso)}, ${horaCorta(iso)}`;

const columnasTurnos: Column<Turno>[] = [
  { key: "vigilante", header: "Vigilante", mobile: "title", render: (t) => vigilantePorId(t.vigilanteId)?.nombre },
  {
    key: "cierre",
    header: "Estado",
    mobile: "status",
    render: (t) => (!t.cerro ? "Abierto ahora" : t.cierre === "cambio_de_usuario" ? "Cerrado por cambio de usuario" : "Cerrado por el vigilante"),
  },
  { key: "abrio", header: "Abrió", render: (t) => cuando(t.abrio) },
  { key: "cerro", header: "Cerró", render: (t) => (t.cerro ? cuando(t.cerro) : null) },
];

export function Porteria({ estado, creado }: { estado: string; creado: boolean }) {
  const [vista, setVista] = useState<Vista>("vigilantes");
  const [lista, setLista] = useState<Vigilante[]>(estado === "vacio" ? [] : vigilantes);
  const [pin, setPin] = useState<Vigilante | null>(null);
  const [pinNuevo, setPinNuevo] = useState(false);
  const [baja, setBaja] = useState<Vigilante | null>(null);
  const [trabajando, setTrabajando] = useState(false);
  /** E1: la acción falló. El diálogo sigue abierto; nunca se muestra un PIN que no se guardó. */
  const [falla, setFalla] = useState<"pin" | "baja" | null>(null);
  const [aviso, setAviso] = useState(creado ? "Vigilante creado. Entrégale en persona el usuario y el PIN temporal." : "");
  const [conflicto, setConflicto] = useState(estado === "normal" || estado === "error-accion");
  const [pagTurnos, setPagTurnos] = useState(1);
  const deTurnoAhora = (v: Vigilante) => turnos.some((t) => t.vigilanteId === v.id && !t.cerro);

  const columnas: Column<Vigilante>[] = [
    { key: "nombre", header: "Nombre", mobile: "title", render: (v) => v.nombre },
    {
      key: "estado",
      header: "Estado",
      mobile: "status",
      render: (v) =>
        // Bloqueado y PIN sin cambiar piden acción (ámbar); el resto toma su tono del texto.
        v.estado === "bloqueado" || v.estado === "pin_temporal" ? <Tag tone="aviso">{textoEstadoVigilante[v.estado]}</Tag> : textoEstadoVigilante[v.estado],
    },
    { key: "usuario", header: "Usuario", render: (v) => v.usuario },
    { key: "empresa", header: "Empresa de seguridad", render: (v) => v.empresa },
  ];

  function ejecutar(cual: "pin" | "baja", fn: () => void) {
    setTrabajando(true);
    setFalla(null);
    setTimeout(() => {
      setTrabajando(false);
      if (estado === "error-accion") return setFalla(cual);
      fn();
    }, 800);
  }

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/porteria" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar portería.
      </Banner>
    );

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/administradora/porteria" />;

  return (
    <>
      <p role="status" className="flex items-start gap-2 type-body empty:hidden">
        {aviso && (
          <>
            <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
            {aviso}
          </>
        )}
      </p>
      {conflicto && (
        <Banner
          tone="warning"
          action={
            <Button size="sm" variant="secondary" onClick={() => {
              setConflicto(false);
              setAviso("Registro revisado. Sigue en la bitácora.");
            }}>
              Marcar revisado
            </Button>
          }
        >
          Al volver la conexión, un registro quedó para revisar. A las 7:12 entró Pedro Gómez con un QR que el residente de A-302 había cancelado mientras la caseta estaba sin internet.
        </Banner>
      )}
      <Tabs
        label="Vista"
        options={[
          { value: "vigilantes", label: "Vigilantes" },
          { value: "turnos", label: "Turnos" },
        ]}
        value={vista}
        onChange={(v) => setVista(v as Vista)}
      >
      {vista === "vigilantes" ? (
        <DataTable
          caption="Vigilantes del conjunto"
          columns={columnas}
          rows={lista}
          rowKey={(v) => v.id}
          loading={estado === "cargando"}
          actions={(v) =>
            v.estado === "dado_de_baja" ? null : (
              <div className="flex flex-wrap gap-2">
                <Button size="sm" variant="secondary" onClick={() => {
                  setPinNuevo(false);
                  setPin(v);
                }}>
                  Restablecer PIN <span className="sr-only">de {v.nombre}</span>
                </Button>
                <Button size="sm" variant="ghost" onClick={() => setBaja(v)}>
                  Dar de baja <span className="sr-only">a {v.nombre}</span>
                </Button>
              </div>
            )
          }
          empty={
            <EmptyState
              title="Aún no hay vigilantes"
              description="Crea uno por persona con «Nuevo vigilante». Ingresan en la caseta con usuario y PIN."
            />
          }
        />
      ) : (
        <div className="flex flex-col gap-4">
          <DataTable
            caption="Turnos de portería"
            columns={columnasTurnos}
            rows={pagina(estado === "vacio" ? [] : turnos, pagTurnos, POR_PAGINA)}
            rowKey={(t) => t.id}
            loading={estado === "cargando"}
            empty={<EmptyState title="Aún no hay turnos" description="Cuando un vigilante ingrese en la caseta, su turno aparece aquí." />}
          />
          <Pagination page={pagTurnos} pageSize={POR_PAGINA} total={estado === "normal" ? turnos.length : 0} onChange={setPagTurnos} label="Páginas de turnos" />
        </div>
      )}

      <Dialog
        open={pin !== null}
        onOpenChange={(o) => {
          if (!o) setPin(null);
          setFalla(null);
        }}
        title={pinNuevo ? `PIN temporal de ${pin?.nombre ?? ""}` : `¿Restablecer el PIN de ${pin?.nombre ?? ""}?`}
        description={
          pinNuevo
            ? "Entrégaselo en persona. Lo cambia en su primer ingreso."
            : `Su PIN actual deja de servir y recibe uno temporal.${pin && deTurnoAhora(pin) ? " Está de turno: su sesión se cierra y el turno queda cerrado por restablecer PIN." : ""}`
        }
        footer={
          pinNuevo ? (
            <Button onClick={() => setPin(null)}>Listo</Button>
          ) : (
            <>
              <Button loading={trabajando} onClick={() => ejecutar("pin", () => {
                setLista((l) => l.map((x) => (x.id === pin!.id ? { ...x, estado: "pin_temporal" } : x)));
                setPinNuevo(true);
              })}>
                Restablecer PIN
              </Button>
              <Button variant="ghost" onClick={() => {
                setPin(null);
                setFalla(null);
              }}>
                Cancelar
              </Button>
            </>
          )
        }
      >
        {falla === "pin" && !pinNuevo && <ErrorAccion que="restablecer el PIN">Su PIN actual sigue sirviendo.</ErrorAccion>}
        {pinNuevo && (
          <dl className="grid grid-cols-2 gap-4">
            <div className="flex flex-col gap-1">
              <dt className="type-caption text-text-tertiary">Usuario</dt>
              <dd className="type-title-2">{pin?.usuario}</dd>
            </div>
            <div className="flex flex-col gap-1">
              <dt className="type-caption text-text-tertiary">PIN temporal</dt>
              <dd className="type-title-2 tabular-nums tracking-code">{PIN_TEMPORAL}</dd>
            </div>
          </dl>
        )}
      </Dialog>

      <Dialog
        open={baja !== null}
        onOpenChange={(o) => {
          if (!o) setBaja(null);
          setFalla(null);
        }}
        title={`¿Dar de baja a ${baja?.nombre ?? ""}?`}
        description={`No puede volver a ingresar a la caseta. Su historial queda en la bitácora.${baja && deTurnoAhora(baja) ? " Está de turno: su turno se cierra ahora." : ""}`}
        footer={
          <>
            <Button variant="danger" loading={trabajando} onClick={() => ejecutar("baja", () => {
              setLista((l) => l.map((x) => (x.id === baja!.id ? { ...x, estado: "dado_de_baja" } : x)));
              setAviso(`${baja!.nombre} quedó dado de baja.`);
              setBaja(null);
            })}>
              Dar de baja
            </Button>
            <Button variant="ghost" onClick={() => {
              setBaja(null);
              setFalla(null);
            }}>
              Cancelar
            </Button>
          </>
        }
      >
        {falla === "baja" ? <ErrorAccion que="dar de baja al vigilante" /> : null}
      </Dialog>
      </Tabs>
    </>
  );
}
