"use client";

import { Estado } from "@/components/ui/Estado";
import { useState, type FormEvent } from "react";
import { CheckCircle, PaperPlaneTilt, PencilSimple, UserMinus } from "@phosphor-icons/react";
import { AHORA, residentes, residentesDeUnidad, resumenCuenta, visitas, type Residente } from "@/data";
import { formatCOP } from "@/lib/format";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Field } from "@/components/ui/Field";
import { Skeleton } from "@/components/ui/DataTable";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { Tag } from "@/components/ui/Status";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { textoEstado as textoEstadoVehiculo, vehiculosDeUnidad } from "../../vehiculos/datos";
import { AVISO_CONTRATO, GRACIA_CONTRATO, cuentaDe, fechaCuenta, finContratoDe, loQueSeCierra, motivoSinCuentaDe, primerNombre, textoCuenta, textoRol, type Cuenta } from "../datos";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { USE_DEMO_DATA } from "@/lib/constants";
import { FichaApi } from "./FichaApi";

const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

const HOY = AHORA.slice(0, 10);

/** Fecha más n días. */
function sumar(dia: string, n: number): string {
  const d = new Date(`${dia}T12:00:00-05:00`);
  d.setDate(d.getDate() + n);
  return d.toISOString().slice(0, 10);
}
const mas7 = (dia: string) => sumar(dia, 7);

/** Días entre hoy y la fecha (negativo si ya pasó). */
const diasHasta = (dia: string) => Math.round((new Date(`${dia}T12:00:00-05:00`).getTime() - new Date(`${HOY}T12:00:00-05:00`).getTime()) / 86_400_000);

/** Contrato del arrendatario: aviso 7 días antes y 3 de gracia después (F6). */
function contratoDe(r: Residente, c: Cuenta): { fase: "por-vencer" | "gracia"; fin: string; cierre: string } | undefined {
  const fin = finContratoDe(r);
  if (r.rol !== "arrendatario" || !fin || c === "retirado") return undefined;
  const dias = diasHasta(fin);
  const cierre = sumar(fin, GRACIA_CONTRATO);
  if (dias >= 0 && dias <= AVISO_CONTRATO) return { fase: "por-vencer", fin, cierre };
  if (dias < 0 && dias >= -GRACIA_CONTRATO) return { fase: "gracia", fin, cierre };
  return undefined;
}

/** Supuesto: núcleo familiar registrado por algunas unidades (los datos de ejemplo no lo traen). */
const familias: Record<string, { nombre: string; parentesco: string }[]> = {
  "A-101": [{ nombre: "Tomás Montes Herazo", parentesco: "Hijo" }],
  "A-301": [{ nombre: "Sofía Sotelo Ríos", parentesco: "Hija" }, { nombre: "Ramiro Sotelo Pérez", parentesco: "Esposo" }],
  "B-503": [{ nombre: "Elena Galeano Ruiz", parentesco: "Esposa" }],
};

/** Qué pasa con la cuenta, en una frase con hechos y fechas. */
function detalleCuenta(r: Residente, c: Cuenta, enviadaHoy: boolean): string {
  const f = fechaCuenta(r);
  if (enviadaHoy) return "Invitación enviada hoy. El enlace vence en 7 días.";
  switch (c) {
    case "invitado":
      return `Invitación enviada el ${fechaCorta(f!)}. El enlace vence el ${fechaCorta(mas7(f!))}.`;
    case "vencido":
      return `Invitación enviada el ${fechaCorta(f!)}. El enlace venció el ${fechaCorta(mas7(f!))} sin activarse.`;
    case "sin-cuenta":
      return motivoSinCuentaDe(r) === "sin-autorizacion"
        ? `No aceptó la autorización de datos el ${fechaCorta(f!)}. Portería lo encuentra por su documento.`
        : "No tiene correo registrado. Portería lo encuentra por su documento.";
    case "retirado":
      return `Acceso cerrado el ${fechaCorta(f!)}. ${loQueSeCierra}.`;
    default: {
      const k = contratoDe(r, c);
      if (k?.fase === "por-vencer") return `Contrato hasta el ${fechaConAnio(k.fin)}. Si el propietario no lo extiende, su acceso se cierra el ${fechaCorta(k.cierre)}.`;
      if (k?.fase === "gracia") return `El contrato terminó el ${fechaCorta(k.fin)}. Si el propietario no lo extiende, su acceso se cierra el ${fechaCorta(k.cierre)}.`;
      const fin = finContratoDe(r);
      return r.rol === "arrendatario" && fin ? `Contrato hasta el ${fechaConAnio(fin)}.` : "Su cuenta está activa.";
    }
  }
}

type Props = { id: string; residente: Residente; estado: string; creado: boolean; agregada?: string };

export function Ficha({ id, ...props }: Props) {
  return USE_DEMO_DATA ? <FichaDemo {...props} /> : <FichaApi id={id} creado={props.creado} agregada={props.agregada} />;
}

function FichaDemo({ residente, estado, creado, agregada }: Omit<Props, "id">) {
  const [correo, setCorreo] = useState(residente.correo);
  const [cuenta, setCuenta] = useState<Cuenta>(cuentaDe(residente));
  const [enviadaHoy, setEnviadaHoy] = useState(false);
  const [aviso, setAviso] = useState<string | null>(creado ? "Propietario guardado sin cuenta." : agregada ? `${agregada.replaceAll(",", ", ")} agregada a su cuenta. Ya la ve en su selector de unidad.` : null);
  const [editando, setEditando] = useState(false);
  const [revocando, setRevocando] = useState(false);
  const [errCorreo, setErrCorreo] = useState<string>();
  const [trabajando, setTrabajando] = useState(false);
  /** E1: qué acción falló. El diálogo sigue abierto y los datos se conservan. */
  const [falla, setFalla] = useState<"reenviar" | "correo" | "revocar" | null>(null);
  const falla1 = estado === "error-accion";

  const nombre = primerNombre(residente.nombre);
  const propietario = residentesDeUnidad(residente.unidadId).find((r) => r.rol === "propietario");
  const otrasUnidades = residentes.filter((r) => r.rol === "propietario" && r.nombre === residente.nombre && r.id !== residente.id);
  const conviven = residentesDeUnidad(residente.unidadId).filter((r) => r.id !== residente.id);

  function enviar(destino: string, desde: "reenviar" | "correo" = "reenviar") {
    setTrabajando(true);
    setFalla(null);
    setTimeout(() => {
      setTrabajando(false);
      if (falla1) return setFalla(desde);
      setCuenta("invitado");
      setEnviadaHoy(true);
      setAviso(`Invitación enviada a ${destino}. El enlace anterior ya no sirve.`);
    }, 800);
  }

  function guardarCorreo(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const nuevo = String(new FormData(e.currentTarget).get("correo") ?? "").trim();
    const usado = residentes.find((r) => r.correo === nuevo.toLowerCase() && r.id !== residente.id);
    const error = !nuevo ? "Escribe el correo" : !CORREO.test(nuevo) ? "Revisa el correo. Le falta algo, como nombre@correo.com" : usado ? `Ya lo usa ${usado.nombre} (${usado.unidadId})` : undefined;
    setErrCorreo(error);
    if (error) {
      e.currentTarget.querySelector("input")?.focus();
      return;
    }
    setTrabajando(true);
    setFalla(null);
    setTimeout(() => {
      setTrabajando(false);
      if (falla1) return setFalla("correo");
      setCorreo(nuevo);
      setEditando(false);
      setCuenta("invitado");
      setEnviadaHoy(true);
      setAviso(`Invitación enviada a ${nuevo}. El enlace anterior ya no sirve.`);
    }, 800);
  }

  function revocar() {
    setTrabajando(true);
    setFalla(null);
    setTimeout(() => {
      setTrabajando(false);
      if (falla1) return setFalla("revocar");
      setRevocando(false);
      setCuenta("retirado");
      setAviso(`Acceso de ${nombre} cerrado. Le avisamos a ${propietario ? primerNombre(propietario.nombre) : "su propietario"}.`);
    }, 800);
  }

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href={`/administradora/residentes/ficha?id=${residente.id}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No se pudo cargar la ficha. Revisa la conexión e intenta de nuevo.
      </Banner>
    );

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={`/administradora/residentes/ficha?id=${residente.id}`} />;

  const cargando = estado === "cargando";
  const contrato = contratoDe(residente, cuenta);
  const sinAutorizacion = cuenta === "sin-cuenta" && motivoSinCuentaDe(residente) === "sin-autorizacion";
  const vehiculos = vehiculosDeUnidad(residente.unidadId);
  const familia = familias[residente.unidadId] ?? [];
  const visitantes = visitas.filter((x) => x.unidadId === residente.unidadId && !x.cancelada);
  const saldo = resumenCuenta(residente.unidadId);
  const invitable = cuenta === "invitado" || cuenta === "vencido";
  const retirable = residente.rol === "arrendatario" && (cuenta === "activo" || cuenta === "invitado" || cuenta === "vencido");

  const acciones = (
    <ButtonGroup align="end" stretch>
      {invitable && (
        <Button icon={PaperPlaneTilt} loading={trabajando} onClick={() => enviar(correo)}>
          {cuenta === "vencido" ? "Enviar enlace nuevo" : "Reenviar invitación"}
        </Button>
      )}
      {/* Supuesto: si no aceptó la autorización, se le reenvía la invitación al mismo correo para que la acepte. */}
      {sinAutorizacion && (
        <Button icon={PaperPlaneTilt} loading={trabajando} onClick={() => enviar(correo)}>
          Reenviar invitación
        </Button>
      )}
      {cuenta === "sin-cuenta" && !sinAutorizacion && (
        <Button icon={PaperPlaneTilt} onClick={() => setEditando(true)}>
          Invitar por correo
        </Button>
      )}
      {invitable && (
        <Button variant="ghost" icon={PencilSimple} onClick={() => setEditando(true)}>
          Corregir el correo
        </Button>
      )}
      {retirable && (
        <Button variant="danger-outline" icon={UserMinus} onClick={() => setRevocando(true)}>
          Revocar acceso
        </Button>
      )}
    </ButtonGroup>
  );

  return (
    <>
      <PageTitle title={residente.nombre} description={`${textoRol[residente.rol]} | Unidad ${residente.unidadId}`} />
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}

      <Panel title="Cuenta">
        {cargando ? (
          <div aria-busy="true" className="flex flex-col gap-2"><span className="sr-only">Cargando</span><Skeleton className="h-6 w-1/3" /><Skeleton className="h-5 w-2/3" /></div>
        ) : (
          <div className="flex flex-col gap-1">
            <p className="flex flex-wrap items-center gap-2 type-body font-semibold">
              <Estado>{textoCuenta[cuenta]}</Estado>
              {contrato && <Tag tone="aviso">{contrato.fase === "gracia" ? "En días de gracia" : "Contrato por vencer"}</Tag>}
            </p>
            <p className="type-body text-text-secondary">{detalleCuenta(residente, cuenta, enviadaHoy)}</p>
          </div>
        )}
        {falla === "reenviar" && <ErrorAccion que="enviar la invitación" />}
        {!cargando && (invitable || cuenta === "sin-cuenta" || retirable) && acciones}
      </Panel>

      <Panel title="Datos">
        {cargando ? <Skeleton className="h-12 w-full" /> : (
        <dl className="grid gap-6 tablet:grid-cols-2">
          <Datum label="Documento">{residente.documento}</Datum>
          <Datum label="Celular">{residente.telefono}</Datum>
          <Datum label="Correo">{cuenta === "sin-cuenta" && !sinAutorizacion ? "Sin correo" : <span className="break-all">{correo}</span>}</Datum>
          {residente.rol === "propietario" ? (
            <Datum label="Vive en la unidad">{residente.viveEnLaUnidad ? "Sí" : "No, la arrienda"}</Datum>
          ) : (
            <Datum label="Lo registró">{propietario ? `${propietario.nombre}, propietario` : "La administración"}</Datum>
          )}
        </dl>
        )}
      </Panel>

      <Panel title={`Unidad ${residente.unidadId}`}>
        {conviven.length > 0 ? (
          <ul className="flex flex-col">
            {conviven.map((r) => (
              <li key={r.id} className="flex min-h-target flex-wrap items-center justify-between gap-x-4 border-b-2 border-divider py-2 last:border-b-0">
                <span className="type-body">
                  {r.nombre} <span className="text-text-secondary">| {textoRol[r.rol]}</span>
                </span>
                <ButtonLink href={`/administradora/residentes/ficha?id=${r.id}`} size="sm" variant="ghost">
                  Ver <span className="sr-only">a {r.nombre}</span>
                </ButtonLink>
              </li>
            ))}
          </ul>
        ) : (
          <p className="type-body text-text-secondary">Nadie más registrado en esta unidad.</p>
        )}
        {otrasUnidades.length > 0 && <p className="type-body-sm text-text-secondary">También es propietario de {otrasUnidades.map((r) => r.unidadId).join(", ")}.</p>}
        {residente.rol === "propietario" && cuenta !== "retirado" && (
          <div>
            <ButtonLink href={`/administradora/residentes/cambiar-propietario?unidad=${residente.unidadId}`} variant="secondary">
              Cambiar propietario
            </ButtonLink>
          </div>
        )}
      </Panel>

      {!cargando && (
        <div className="grid gap-6 desktop:grid-cols-2 desktop:items-start">
          <Panel title="Vehículos">
            {vehiculos.length ? (
              <ul className="flex flex-col">
                {vehiculos.map((x) => (
                  <li key={x.id} className="flex min-h-target flex-wrap items-center justify-between gap-x-4 border-b-2 border-divider py-2 last:border-b-0">
                    <span className="flex items-center gap-3 type-body">
                      {x.placa}
                      <Estado>{textoEstadoVehiculo[x.estado]}</Estado>
                    </span>
                    <ButtonLink href={`/administradora/vehiculos/detalle?id=${x.id}`} size="sm" variant="ghost">
                      Ver <span className="sr-only">{x.placa}</span>
                    </ButtonLink>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="type-body text-text-secondary">Sin vehículos registrados.</p>
            )}
          </Panel>

          <Panel title="Núcleo familiar">
            {familia.length ? (
              <ul className="flex flex-col">
                {familia.map((f) => (
                  <li key={f.nombre} className="flex min-h-target items-center border-b-2 border-divider py-2 type-body last:border-b-0">
                    {f.nombre} <span className="ml-2 text-text-secondary">| {f.parentesco}</span>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="type-body text-text-secondary">Nadie registrado.</p>
            )}
          </Panel>

          <Panel title="Visitantes">
            {visitantes.length ? (
              <ul className="flex flex-col">
                {visitantes.map((x) => (
                  <li key={x.id} className="flex min-h-target items-center border-b-2 border-divider py-2 type-body last:border-b-0">
                    {x.nombreVisitante} <span className="ml-2 text-text-secondary">| {x.tipo === "frecuente" ? "Frecuente" : `${fechaCorta(x.inicio)}`}</span>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="type-body text-text-secondary">Sin visitantes registrados.</p>
            )}
          </Panel>

          <Panel title="Estado de cuenta">
            <dl>
              <Datum label="Saldo de la unidad" numeric={saldo.saldoPendiente > 0}>
                {saldo.saldoPendiente > 0 ? `${formatCOP(saldo.saldoPendiente)} | ${saldo.cuotasVencidas === 1 ? "1 cuota vencida" : `${saldo.cuotasVencidas} cuotas vencidas`}` : "Al día"}
              </Datum>
            </dl>
            <div>
              <ButtonLink href={`/administradora/cuotas/estado-de-cuenta?unidad=${residente.unidadId}`} size="sm" variant="ghost">
                Ver estado de cuenta
              </ButtonLink>
            </div>
          </Panel>
        </div>
      )}

      <Dialog
        open={editando}
        onOpenChange={(o) => {
          setEditando(o);
          setErrCorreo(undefined);
          setFalla(null);
        }}
        title={cuenta === "sin-cuenta" ? "Invitar por correo" : "Corregir el correo"}
        description={cuenta === "sin-cuenta" ? "Le enviamos la invitación para activar su cuenta." : "Le enviamos un enlace nuevo. El anterior deja de servir."}
        footer={
          <>
            <Button type="submit" form="form-correo" loading={trabajando}>
              {cuenta === "sin-cuenta" ? "Guardar e invitar" : "Guardar y reenviar"}
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        <form id="form-correo" noValidate onSubmit={guardarCorreo} className="flex flex-col gap-4">
          {falla === "correo" && <ErrorAccion que="enviar la invitación" />}
          <Field label="Correo" name="correo" type="email" inputMode="email" defaultValue={cuenta === "sin-cuenta" ? undefined : correo} error={errCorreo} required />
        </form>
      </Dialog>

      <Dialog
        open={revocando}
        onOpenChange={(o) => {
          setRevocando(o);
          setFalla(null);
        }}
        title={`¿Revocar el acceso de ${nombre}?`}
        description={`Deja de entrar a la app de inmediato. ${loQueSeCierra}. Le avisamos al propietario.`}
        footer={
          <>
            <Button variant="danger" loading={trabajando} onClick={revocar}>
              Revocar acceso
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        {falla === "revocar" ? <ErrorAccion que="revocar el acceso" /> : null}
      </Dialog>
    </>
  );
}
