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
import { ErrorAccion } from "@/components/ui/Estados";
import { USE_DEMO_DATA } from "@/lib/constants";
import { MiHogarApi } from "./MiHogarApi";

export type Persona = { id?: string; nombre: string; documento: string };

/** Lo que muestra Mi hogar, venga de la demo o de la API. */
export interface DatosHogar {
  esPropietario: boolean;
  vive: boolean;
  familia: Persona[];
  arrendatario?: { nombre: string; correo: string; finContrato: string; activo: boolean };
  /** Fin del contrato propio, para el arrendatario. */
  finPropio?: string;
}

/** Con la API. Cada acción devuelve el problema si lo hubo. */
export interface ApiHogar {
  agregar: (p: Persona) => Promise<Persona | { documento: string } | "error">;
  quitar: (p: Persona) => Promise<boolean>;
  restaurar: (p: Persona) => Promise<boolean>;
  extender: (fin: string) => Promise<string | "error" | undefined>;
  retirar: () => Promise<boolean>;
  reenviar: () => Promise<boolean>;
}

function desdeDemo(escenario: Escenario, estado: string): DatosHogar {
  const h = hogarDe(escenario);
  return {
    esPropietario: h.yo.rol === "propietario",
    vive: h.yo.viveEnLaUnidad,
    familia: h.familia,
    arrendatario: h.arrendatario && { nombre: h.arrendatario.nombre, correo: h.arrendatario.correo, finContrato: h.arrendatario.finContrato, activo: estado !== "sin-activar" },
    finPropio: escenario === "arrendatario" ? h.yo.finContrato : undefined,
  };
}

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

export function MiHogar(props: { escenario: Escenario; estado: string; invitado?: string; unidad?: string }) {
  if (!USE_DEMO_DATA) return <MiHogarApi invitado={props.invitado} unidad={props.unidad} />;
  return <VistaHogar {...props} datos={desdeDemo(props.escenario, props.estado)} />;
}

export function VistaHogar({ escenario, estado, invitado, datos: h, api }: { escenario: Escenario; estado: string; invitado?: string; datos: DatosHogar; api?: ApiHogar }) {
  const { esPropietario, vive } = h;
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
  /** E1: qué acción falló con la API. */
  const [falla, setFalla] = useState<"agregar" | "quitar" | "extender" | "retirar" | "reenviar" | null>(null);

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
  const sinActivar = arr ? !arr.activo : false;

  // Contrato del arrendatario: aviso 7 días antes y 3 días de gracia después.
  const fin = !esPropietario ? h.finPropio : arr?.finContrato;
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
    const form = e.currentTarget;
    if (primero) return (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
    const listo = (p: Persona) => {
      setFamilia((f) => [...f, p]);
      setAgregando(false);
      setAviso(`Listo. Portería ya encuentra a ${primerNombre(nombre)} por su documento.`);
    };
    if (!api) return listo({ nombre, documento });
    setTrabajando(true);
    setFalla(null);
    void api.agregar({ nombre, documento }).then((r) => {
      setTrabajando(false);
      if (r === "error") return setFalla("agregar");
      if ("id" in r) return listo(r);
      setErrFam({ documento: r.documento });
      (form.elements.namedItem("documento") as HTMLElement | null)?.focus();
    });
  }

  function extender(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const nuevo = String(new FormData(e.currentTarget).get("fin") ?? "");
    const error = !nuevo ? "Elige la nueva fecha de fin" : nuevo <= arr!.finContrato ? `Elige una fecha después del ${fechaCorta(arr!.finContrato)}` : undefined;
    setErrFin(error);
    const input = e.currentTarget.querySelector("input");
    if (error) return input?.focus();
    const listo = () => {
      setArr({ ...arr!, finContrato: nuevo });
      setExtendiendo(false);
      setAviso(`Contrato de ${primerNombre(arr!.nombre)} extendido hasta el ${fechaConAnio(nuevo)}.`);
    };
    if (!api) return listo();
    setTrabajando(true);
    setFalla(null);
    void api.extender(nuevo).then((r) => {
      setTrabajando(false);
      if (r === "error") return setFalla("extender");
      if (r) {
        setErrFin(r);
        return input?.focus();
      }
      listo();
    });
  }

  function retirar() {
    setTrabajando(true);
    setFalla(null);
    const listo = () => {
      setTrabajando(false);
      setRetirando(false);
      setAviso(`Acceso de ${primerNombre(arr!.nombre)} cerrado. Le avisamos a la administración.`);
      setArr(undefined);
    };
    if (!api) return void setTimeout(listo, 800);
    void api.retirar().then((ok) => {
      if (ok) return listo();
      setTrabajando(false);
      setFalla("retirar");
    });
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
      {(falla === "quitar" || falla === "reenviar") && <ErrorAccion que={falla === "quitar" ? "quitar a la persona" : "reenviar la invitación"} />}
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
                  const quitar = () => {
                    setQuitado({ p, i: familia.indexOf(p) });
                    setFamilia((f) => f.filter((x) => x !== p));
                    setAviso(null);
                  };
                  if (!api) return quitar();
                  setFalla(null);
                  void api.quitar(p).then((ok) => (ok ? quitar() : setFalla("quitar")));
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
                  <Button
                    variant="ghost"
                    disabled={offline}
                    onClick={() => {
                      const listo = () => setAviso(`Le enviamos de nuevo la invitación a ${primerNombre(arr.nombre)}.`);
                      if (!api) return listo();
                      setFalla(null);
                      void api.reenviar().then((ok) => (ok ? listo() : setFalla("reenviar")));
                    }}
                  >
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
          const q = quitado;
          setFamilia((f) => f.toSpliced(q.i, 0, q.p));
          setQuitado(null);
          if (api) void api.restaurar(q.p).then((ok) => {
            if (ok) return;
            setFamilia((f) => f.filter((x) => x !== q.p));
            setFalla("quitar");
          });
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
            <Button type="submit" form="form-familia" loading={trabajando}>
              Agregar
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        <form id="form-familia" noValidate onSubmit={agregar} className="flex flex-col gap-4">
          {falla === "agregar" && <ErrorAccion que="agregar a la persona" />}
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
                <Button type="submit" form="form-extender" loading={trabajando}>
                  Extender
                </Button>
                <DialogClose asChild>
                  <Button variant="ghost">Cancelar</Button>
                </DialogClose>
              </>
            }
          >
            <form id="form-extender" noValidate onSubmit={extender} className="flex flex-col gap-4">
              {falla === "extender" && <ErrorAccion que="extender el contrato" />}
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
          >
            {falla === "retirar" ? <ErrorAccion que="retirar al arrendatario" /> : null}
          </Dialog>
        </>
      )}
    </>
  );
}
