"use client";

import { useState, useSyncExternalStore, type FormEvent } from "react";
import { Link } from "@/i18n/navigation";
import { CheckCircle, IdentificationCard } from "@phosphor-icons/react";
import { AHORA, residentes } from "@/data";
import { actualizarDemo, useDemo } from "@/lib/demo/store";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Radio } from "@/components/ui/Choice";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { FieldNote, TextArea } from "@/components/ui/Field";
import { UndoToast } from "@/components/ui/UndoToast";
import { Skeleton } from "@/components/ui/DataTable";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { USE_DEMO_DATA } from "@/lib/constants";
import { DetalleApi } from "./DetalleApi";
import { motivosRechazo, parqueaderosDe, textoAlerta, textoEstado, textoOrigen, textoTipo, vehiculoPorId, vehiculosAdmin, type VehiculoAdmin } from "../datos";

export const OTRO = "otro";
const HOY = AHORA.slice(0, 10);

const sinSuscripcion = () => () => {};
/** `false` en el servidor y en la hidratación; `true` cuando ya se leyó el almacén del navegador. */
const useMontado = () => useSyncExternalStore(sinSuscripcion, () => true, () => false);

/** `id`: el vehículo pedido; `vehiculo`: el de ejemplo que encontró el servidor (o el de respaldo). */
export function Detalle(props: { id: string; vehiculo: VehiculoAdmin; estado: string }) {
  return USE_DEMO_DATA ? <DetalleDemo {...props} /> : <DetalleApi id={props.id} />;
}

function DetalleDemo({ id, vehiculo, estado }: { id: string; vehiculo: VehiculoAdmin; estado: string }) {
  // Con datos, el vehículo sale del almacén de la demo y lo que se decide aquí le llega al residente.
  // Los demás escenarios de la barra de estados trabajan sobre una copia local.
  const usaAlmacen = estado === "normal";
  const { vehiculos } = useDemo();
  const montado = useMontado();
  const [local, setLocal] = useState(vehiculo);
  const guardado = vehiculoPorId(id, vehiculos);
  const v = usaAlmacen ? (guardado ?? vehiculo) : local;
  /** Hasta leer el almacén no se sabe cómo está un vehículo creado en la demo. */
  const esperando = usaAlmacen && !guardado && !montado && id !== vehiculo.id;
  const setV = (cambio: (x: VehiculoAdmin) => VehiculoAdmin) =>
    usaAlmacen ? actualizarDemo((d) => ({ ...d, vehiculos: d.vehiculos.map((x) => (x.id === v.id ? cambio(x) : x)) })) : setLocal(cambio);
  const [rechazando, setRechazando] = useState(false);
  const [motivo, setMotivo] = useState<string | null>(null);
  const [errMotivo, setErrMotivo] = useState<string>();
  const [dandoBaja, setDandoBaja] = useState(false);
  const [trabajando, setTrabajando] = useState(false);
  const [aviso, setAviso] = useState<string | null>(null);
  const [deshacer, setDeshacer] = useState<{ antes: VehiculoAdmin; msg: string } | null>(null);
  /** E1: la acción falló. El diálogo sigue abierto y lo elegido se conserva. */
  const [falla, setFalla] = useState<"aprobar" | "rechazar" | "dar de baja" | null>(null);

  const residente = residentes.find((r) => r.id === v.residenteId);
  const parqueaderos = parqueaderosDe(v.unidadId);
  const otraUnidad = (usaAlmacen ? vehiculos : vehiculosAdmin).find((x) => x.placa === v.placa && x.id !== v.id && x.estado === "aprobado");

  function cambiar(cambios: Partial<VehiculoAdmin>, texto: string) {
    setTrabajando(true);
    setFalla(null);
    const antes = v;
    setTimeout(() => {
      if (estado === "error-accion") {
        setTrabajando(false);
        setFalla(cambios.estado === "aprobado" ? "aprobar" : cambios.estado === "rechazado" ? "rechazar" : "dar de baja");
        return;
      }
      setV((x) => ({ ...x, ...cambios }));
      if (cambios.estado === "dado_de_baja") {
        setV((x) => ({ ...x, baja: { fecha: HOY, por: "administracion" } }));
        setAviso(texto);
      }
      else setDeshacer({ antes, msg: texto });
      setTrabajando(false);
      setRechazando(false);
      setDandoBaja(false);
    }, 800);
  }

  function rechazar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const otro = String(new FormData(e.currentTarget).get("otro") ?? "").trim();
    const texto = motivo === OTRO ? otro : motivo;
    const error = !motivo ? "Elige el motivo" : !texto ? "Escribe el motivo" : undefined;
    setErrMotivo(error);
    if (error) return (e.currentTarget.querySelector(motivo ? "textarea" : "input") as HTMLElement | null)?.focus();
    cambiar({ estado: "rechazado", motivoRechazo: texto! }, `${v.placa} rechazado. Le avisamos a ${residente?.nombre.split(" ")[0]} con el motivo.`);
  }

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href={`/administradora/vehiculos/detalle?id=${v.id}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No se pudo cargar el vehículo. Revisa la conexión e intenta de nuevo.
      </Banner>
    );

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={`/administradora/vehiculos/detalle?id=${v.id}`} />;

  if (estado === "cargando" || esperando)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-8 w-1/3" />
        <div className="grid gap-6 desktop:grid-cols-2">
          <Skeleton className="h-64 w-full rounded-lg" />
          <Skeleton className="h-64 w-full rounded-lg" />
        </div>
      </div>
    );

  return (
    <>
      <PageTitle title={v.placa} description={`${textoTipo[v.tipo]} ${v.marca}, ${v.color.toLowerCase()} | Unidad ${v.unidadId}`} />
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}

      {v.estado === "por_aprobar" && v.alertas.length > 0 && (
        <Banner tone="warning">
          <span className="flex flex-col gap-1">
            {v.alertas.map((a) => (
              <span key={a}>
                {textoAlerta[a]}
                {a === "placa_en_otra_unidad" && otraUnidad && (
                  <>
                    {" "}(
                    <Link href={`/administradora/vehiculos/detalle?id=${otraUnidad.id}`} className="underline underline-offset-4">
                      {otraUnidad.unidadId}
                    </Link>
                    )
                  </>
                )}
                .
              </span>
            ))}
            <span>Las alertas informan; tú decides si apruebas.</span>
          </span>
        </Banner>
      )}

      <div className="grid gap-6 desktop:grid-cols-2 desktop:items-start">
        <Panel title="Tarjeta de propiedad">
          {v.estado === "por_aprobar" || v.estado === "aprobado" ? (
          <div role="img" aria-label={`Foto de la tarjeta de propiedad de ${v.placa}`} className="flex aspect-video flex-col items-center justify-center gap-2 rounded-md bg-surface-subtle text-text-tertiary">
            <IdentificationCard size={40} aria-hidden />
            <span className="type-caption">Foto de la tarjeta</span>
          </div>
          ) : (
            <p className="type-body text-text-secondary">{v.estado === "rechazado" ? "Se guarda hasta que el residente la corrija." : "Se borró al dar de baja el vehículo."}</p>
          )}
          <dl>
            <Datum label="Placa registrada, para comparar">{v.placa}</Datum>
          </dl>
          <p className="type-body-sm text-text-secondary">Solo tú la ves. Portería nunca la ve.</p>
        </Panel>

        <Panel title="Registro">
          <dl className="grid gap-6 tablet:grid-cols-2">
            <Datum label="Estado">{textoEstado[v.estado]}</Datum>
            <Datum label="Registrado">{fechaConAnio(v.registrado)}</Datum>
            <Datum label="Residente">{residente?.nombre}</Datum>
            <Datum label="Unidad">{v.unidadId}</Datum>
            <Datum label="Parqueaderos de la unidad">{parqueaderos.length ? parqueaderos.join(", ") : "Ninguno asignado"}</Datum>
            <Datum label="Registrado por">{textoOrigen[v.origen]}</Datum>
            {v.estado === "rechazado" && <Datum label="Motivo del rechazo">{v.motivoRechazo}</Datum>}
            {v.corregido && v.estado === "por_aprobar" && (
              <Datum label="Reenviado tras corregir">{`${fechaCorta(v.corregido.fecha)}. Lo rechazaste por: ${v.corregido.motivo}`}</Datum>
            )}
            {v.estado === "dado_de_baja" && v.baja && (
              <Datum label="Dado de baja">
                {v.baja.por === "fin-contrato"
                  ? `${fechaCorta(v.baja.fecha)}. Solo, al cerrarse el acceso del arrendatario por fin de contrato`
                  : `${fechaCorta(v.baja.fecha)}. Por la administración`}
              </Datum>
            )}
          </dl>
        </Panel>
      </div>

      {falla === "aprobar" && <ErrorAccion que="aprobar el vehículo" />}
      {v.estado === "por_aprobar" && (
        <ActionBar>
          <Button loading={trabajando && !rechazando} onClick={() => cambiar({ estado: "aprobado" }, `${v.placa} aprobado. Portería ya lo ve como autorizado y le avisamos al residente.`)}>
            Aprobar
          </Button>
          <Button variant="danger-outline" onClick={() => setRechazando(true)}>
            Rechazar
          </Button>
        </ActionBar>
      )}
      {v.estado === "aprobado" && (
        <ActionBar>
          <Button variant="danger-outline" onClick={() => setDandoBaja(true)}>
            Dar de baja
          </Button>
        </ActionBar>
      )}
      <UndoToast
        open={deshacer !== null}
        message={deshacer?.msg ?? ""}
        onClose={() => setDeshacer(null)}
        onUndo={() => {
          if (deshacer) setV(() => deshacer.antes);
          setDeshacer(null);
          setAviso(null);
        }}
      />

      <Dialog
        open={rechazando}
        onOpenChange={(o) => {
          setRechazando(o);
          setErrMotivo(undefined);
          setFalla(null);
        }}
        title={`Rechazar ${v.placa}`}
        description="El residente ve el motivo y puede corregirlo."
        footer={
          <>
            <Button type="submit" form="form-rechazo" variant="danger" loading={trabajando}>
              Rechazar
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        <form id="form-rechazo" noValidate onSubmit={rechazar} className="flex flex-col gap-2">
          {falla === "rechazar" && <ErrorAccion que="rechazar el vehículo" />}
          <fieldset className="flex flex-col" aria-describedby={errMotivo && !motivo ? "motivo-note" : undefined}>
            <legend className="mb-2 type-label">Motivo</legend>
            {[...motivosRechazo, OTRO].map((m) => (
              <Radio key={m} name="motivo" value={m} label={m === OTRO ? "Otro" : m} checked={motivo === m} onChange={() => { setMotivo(m); setErrMotivo(undefined); }} />
            ))}
          </fieldset>
          {motivo === OTRO && <TextArea label="Escribe el motivo" name="otro" maxLength={160} error={errMotivo} />}
          {errMotivo && motivo !== OTRO && <FieldNote id="motivo-note" error={errMotivo} />}
        </form>
      </Dialog>

      <Dialog
        open={dandoBaja}
        onOpenChange={(o) => {
          setDandoBaja(o);
          setFalla(null);
        }}
        title={`¿Dar de baja ${v.placa}?`}
        description="Deja de salir como autorizado en portería desde ya. Le avisamos al residente."
        footer={
          <>
            <Button variant="danger" loading={trabajando} onClick={() => cambiar({ estado: "dado_de_baja" }, `${v.placa} dado de baja. Portería ya no lo ve como autorizado.`)}>
              Dar de baja
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        {falla === "dar de baja" ? <ErrorAccion que="dar de baja el vehículo" /> : null}
      </Dialog>
    </>
  );
}
