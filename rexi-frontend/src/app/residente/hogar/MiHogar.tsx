"use client";

import { useState, type FormEvent } from "react";
import { CheckCircle, Plus, UserPlus } from "@phosphor-icons/react";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Field, FieldNote } from "@/components/ui/Field";
import { Checkbox } from "@/components/ui/Choice";
import { UndoToast } from "@/components/ui/UndoToast";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { loQueSeCierra, primerNombre, textoFinContrato } from "../../administradora/residentes/datos";
import { AVISO, GRACIA, diasHasta, hogarDe, sumarDias, type Escenario } from "./hogar";
import { ButtonGroup } from "@/components/ui/ButtonGroup";

type Persona = { nombre: string; documento: string };

const colFamilia: Column<Persona>[] = [
  { key: "nombre", header: "Nombre", mobile: "title", render: (p) => p.nombre },
  { key: "documento", header: "Documento", wide: true, render: (p) => p.documento },
];

function Seccion({ titulo, descripcion, accion, children }: { titulo: string; descripcion: string; accion?: React.ReactNode; children: React.ReactNode }) {
  return (
    <section className="flex flex-col gap-4">
      <div className="flex flex-col gap-4 tablet:flex-row tablet:items-end tablet:justify-between">
        <div className="flex flex-col gap-1">
          <h2 className="type-title-3">{titulo}</h2>
          <p className="type-body text-text-secondary">{descripcion}</p>
        </div>
        {accion}
      </div>
      {children}
    </section>
  );
}

export function MiHogar({ escenario, estado, invitado }: { escenario: Escenario; estado: string; invitado?: string }) {
  const h = hogarDe(escenario);
  const esPropietario = h.yo.rol === "propietario";
  const vive = h.yo.viveEnLaUnidad;
  const [familia, setFamilia] = useState(estado === "vacio" ? [] : h.familia);
  const [quitado, setQuitado] = useState<{ p: Persona; i: number } | null>(null);
  const [agregando, setAgregando] = useState(false);
  const [errFam, setErrFam] = useState<{ nombre?: string; documento?: string; permiso?: string }>({});
  const [arr, setArr] = useState(estado === "vacio" ? undefined : h.arrendatario);
  const [extendiendo, setExtendiendo] = useState(false);
  const [errFin, setErrFin] = useState<string>();
  const [retirando, setRetirando] = useState(false);
  const [trabajando, setTrabajando] = useState(false);
  const [aviso, setAviso] = useState<string | null>(invitado ? `${invitado} ya tiene acceso. Le enviamos la invitación a su correo.` : null);

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href={`/residente/hogar?escenario=${escenario}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No se pudo cargar tu hogar. Revisa la conexión e intenta de nuevo.
      </Banner>
    );

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={`/residente/hogar?escenario=${escenario}`} />;

  const cargando = estado === "cargando";
  const offline = estado === "sin-conexion";
  // H01: invitado que aún no activa su cuenta. Ya tiene acceso en portería; la app la usa cuando active.
  const sinActivar = estado === "sin-activar";

  // Contrato del arrendatario: aviso 7 días antes y 3 días de gracia después.
  const fin = escenario === "arrendatario" ? h.yo.finContrato : arr?.finContrato;
  const dias = fin ? diasHasta(fin) : Infinity;
  const cierre = fin ? sumarDias(fin, GRACIA) : undefined;
  const avisoContrato = !cargando && fin && dias <= AVISO;

  function agregar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const nombre = String(d.get("nombre") ?? "").trim();
    const documento = String(d.get("documento") ?? "").trim();
    const next = {
      nombre: nombre ? undefined : "Escribe el nombre completo",
      documento: !documento ? "Escribe el documento" : familia.some((p) => p.documento === documento) ? "Esa persona ya está en tu hogar" : undefined,
      permiso: d.get("permiso") ? undefined : "Confirma que tienes su autorización",
    };
    setErrFam(next);
    const primero = next.nombre ? "nombre" : next.documento ? "documento" : next.permiso ? "permiso" : null;
    if (primero) return (e.currentTarget.elements.namedItem(primero) as HTMLElement | null)?.focus();
    setFamilia((f) => [...f, { nombre, documento }]);
    setAgregando(false);
    setAviso(`Listo. Portería ya encuentra a ${primerNombre(nombre)} por su documento.`);
  }

  function extender(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const nuevo = String(new FormData(e.currentTarget).get("fin") ?? "");
    const error = !nuevo ? "Elige la nueva fecha de fin" : nuevo <= arr!.finContrato ? `Elige una fecha después del ${fechaCorta(arr!.finContrato)}` : undefined;
    setErrFin(error);
    if (error) return e.currentTarget.querySelector("input")?.focus();
    setArr({ ...arr!, finContrato: nuevo });
    setExtendiendo(false);
    setAviso(`Contrato de ${primerNombre(arr!.nombre)} extendido hasta el ${fechaConAnio(nuevo)}.`);
  }

  function retirar() {
    setTrabajando(true);
    setTimeout(() => {
      setTrabajando(false);
      setRetirando(false);
      setAviso(`Acceso de ${primerNombre(arr!.nombre)} cerrado. Le avisamos a la administración.`);
      setArr(undefined);
    }, 800);
  }

  const invitar = offline ? (
    <Button icon={UserPlus} disabled block>
      Invitar arrendatario
    </Button>
  ) : (
    <ButtonLink href="/residente/hogar/arrendatario" icon={UserPlus} block>
      Invitar arrendatario
    </ButtonLink>
  );
  const botonAgregar = (
    <Button icon={Plus} onClick={() => setAgregando(true)} disabled={offline} block>
      Agregar persona
    </Button>
  );

  return (
    <>
      {offline && <SinConexion />}
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}

      {avisoContrato && (
        <Banner
          tone={dias < 0 ? "error" : "warning"}
          action={
            esPropietario ? (
              <Button size="sm" variant="secondary" disabled={offline} onClick={() => setExtendiendo(true)}>
                Extender contrato
              </Button>
            ) : undefined
          }
        >
          {textoFinContrato({ paraPropietario: esPropietario, nombre: arr ? primerNombre(arr.nombre) : "", dias, fin: fechaCorta(fin!), cierre: fechaCorta(cierre!) })}
        </Banner>
      )}

      {vive && (
        <Seccion titulo="Núcleo familiar" descripcion="Quienes viven contigo. No necesitan cuenta: portería los encuentra por su documento." accion={familia.length > 0 ? botonAgregar : undefined}>
          <DataTable layout="cards"
            caption="Núcleo familiar"
            columns={colFamilia}
            rows={familia}
            loading={cargando}
            rowKey={(p) => p.documento}
            actions={(p) => (
              <Button
                size="sm"
                variant="ghost"
                disabled={offline}
                onClick={() => {
                  setQuitado({ p, i: familia.indexOf(p) });
                  setFamilia((f) => f.filter((x) => x !== p));
                  setAviso(null);
                }}
              >
                Quitar <span className="sr-only">a {p.nombre}</span>
              </Button>
            )}
            empty={<EmptyState title="Aún no agregas a nadie" description="Agrega a quienes viven contigo para que portería los reconozca." action={botonAgregar} />}
          />
        </Seccion>
      )}

      {esPropietario && (
        <Seccion titulo="Arrendatario" descripcion="Tiene acceso desde que lo invitas hasta que termina su contrato.">
          {cargando ? (
            <div aria-busy="true"><span className="sr-only">Cargando</span><Skeleton className="h-24 w-full rounded-lg" /></div>
          ) : arr ? (
            <div className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card tablet:flex-row tablet:items-center tablet:justify-between">
              <div className="flex flex-col gap-1">
                <p className="type-title-3">{arr.nombre}</p>
                <p className="type-body text-text-secondary">
                  {sinActivar && (
                    <>
                      Aún no activa su cuenta <span aria-hidden className="mx-2 inline-block h-4 w-0.5 bg-divider align-middle" />{" "}
                    </>
                  )}
                  Contrato hasta el {fechaConAnio(arr.finContrato)} <span aria-hidden className="mx-2 inline-block h-4 w-0.5 bg-divider align-middle" /> <span className="break-all">{arr.correo}</span>
                </p>
              </div>
              <ButtonGroup align="end" stretch>
                <Button variant="danger-outline" disabled={offline} onClick={() => setRetirando(true)}>
                  Retirar
                </Button>
                {sinActivar ? (
                  <Button variant="ghost" disabled={offline} onClick={() => setAviso(`Le enviamos de nuevo la invitación a ${primerNombre(arr.nombre)}.`)}>
                    Reenviar invitación
                  </Button>
                ) : (
                  !avisoContrato && (
                    <Button variant="ghost" disabled={offline} onClick={() => setExtendiendo(true)}>
                      Extender contrato
                    </Button>
                  )
                )}
              </ButtonGroup>
            </div>
          ) : (
            <div className="flex flex-col items-center gap-2 rounded-lg bg-surface shadow-card p-card text-center">
              <p className="type-title-3">Tu unidad no tiene arrendatario</p>
              <p className="type-body-sm text-text-secondary">Si la arriendas, invítalo para que entre con su propia cuenta.</p>
              <div className="mt-2">{invitar}</div>
            </div>
          )}
        </Seccion>
      )}

      <UndoToast
        open={quitado !== null}
        message={quitado ? `${primerNombre(quitado.p.nombre)} ya no está en tu hogar.` : ""}
        onUndo={() => {
          if (!quitado) return;
          setFamilia((f) => f.toSpliced(quitado.i, 0, quitado.p));
          setQuitado(null);
        }}
        onClose={() => setQuitado(null)}
      />

      <Dialog
        open={agregando}
        onOpenChange={(o) => {
          setAgregando(o);
          setErrFam({});
        }}
        title="Agregar persona"
        description="Vive contigo. No necesita cuenta."
        footer={
          <>
            <Button type="submit" form="form-familia">
              Agregar
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        <form id="form-familia" noValidate onSubmit={agregar} className="flex flex-col gap-4">
          <Field label="Nombre completo" name="nombre" autoComplete="off" error={errFam.nombre} required />
          <Field label="Documento" name="documento" help="Si es menor de edad, el de la tarjeta de identidad" error={errFam.documento} required />
          <div className="flex flex-col">
            <Checkbox name="permiso" label="Me autorizó, o soy su representante legal" aria-invalid={errFam.permiso ? true : undefined} aria-describedby={errFam.permiso ? "permiso-note" : undefined} />
            {errFam.permiso && <FieldNote id="permiso-note" error={errFam.permiso} />}
          </div>
        </form>
      </Dialog>

      {arr && (
        <>
          <Dialog
            open={extendiendo}
            onOpenChange={(o) => {
              setExtendiendo(o);
              setErrFin(undefined);
            }}
            title="Extender contrato"
            description={`${arr.nombre} sigue con acceso hasta la nueva fecha.`}
            footer={
              <>
                <Button type="submit" form="form-extender">
                  Extender
                </Button>
                <DialogClose asChild>
                  <Button variant="ghost">Cancelar</Button>
                </DialogClose>
              </>
            }
          >
            <form id="form-extender" noValidate onSubmit={extender}>
              <Field label="Nuevo fin del contrato" name="fin" type="date" min={sumarDias(arr.finContrato, 1)} error={errFin} required />
            </form>
          </Dialog>

          <Dialog
            open={retirando}
            onOpenChange={setRetirando}
            title={`¿Retirar a ${primerNombre(arr.nombre)}?`}
            description={`Deja de entrar a la app de inmediato. ${loQueSeCierra}. Le avisamos a la administración.`}
            footer={
              <>
                <Button variant="danger" loading={trabajando} onClick={retirar}>
                  Retirar arrendatario
                </Button>
                <DialogClose asChild>
                  <Button variant="ghost">Cancelar</Button>
                </DialogClose>
              </>
            }
          />
        </>
      )}
    </>
  );
}
