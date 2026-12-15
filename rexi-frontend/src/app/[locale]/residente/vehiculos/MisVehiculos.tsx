"use client";

import { useState } from "react";
import { CheckCircle, PencilSimple, Plus } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { SinAccesoRol, viveAhi, type Rol } from "../rol";
import { PageTitle } from "@/app/_wireframes/Shell";
import { actualizarDemo, useDemo } from "@/lib/demo/store";
import { mientrasTanto, textoEstado, textoTipo, vehiculoPorId, vehiculosDeUnidad, type VehiculoAdmin } from "../../administradora/vehiculos/datos";
import { iconoDeVehiculo } from "@/components/ui/iconos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { MisVehiculosApi } from "./MisVehiculosApi";

/** Qué significa cada estado para el residente, en una frase. */
export const ayuda: Record<VehiculoAdmin["estado"], string> = {
  por_aprobar: mientrasTanto,
  aprobado: "Portería lo ve como autorizado.",
  rechazado: "Corrígelo y vuelve a enviarlo.",
  dado_de_baja: "Ya no sale como autorizado en portería.",
};

/** `enviado`: id del vehículo que el formulario acaba de guardar. */
export function MisVehiculos(props: { unidad: string; estado: string; enviado?: string; rol?: Rol }) {
  return USE_DEMO_DATA ? <MisVehiculosDemo {...props} /> : <MisVehiculosApi enviado={props.enviado} />;
}

/** Confirmación de «Retirar» (por aprobar) o «Dar de baja» (aprobado), con los textos del prototipo. */
export function ConfirmarBaja({
  vehiculo,
  trabajando,
  onConfirm,
  onClose,
}: {
  vehiculo: { placa: string; pendiente: boolean } | null;
  trabajando: boolean;
  onConfirm: () => void;
  onClose: () => void;
}) {
  return (
    <Dialog
      open={vehiculo !== null}
      onOpenChange={(o) => !o && onClose()}
      title={vehiculo?.pendiente ? `¿Retirar la solicitud de ${vehiculo.placa}?` : `¿Dar de baja ${vehiculo?.placa ?? ""}?`}
      description={vehiculo?.pendiente ? "La administración ya no lo revisa. Para usarlo tienes que registrarlo de nuevo." : "Deja de salir como autorizado en portería desde ya. Para volver a usarlo tienes que registrarlo de nuevo."}
      footer={
        <>
          <Button variant="danger" loading={trabajando} onClick={onConfirm}>
            {vehiculo?.pendiente ? "Retirar solicitud" : "Dar de baja"}
          </Button>
          <DialogClose asChild>
            <Button variant="ghost">Cancelar</Button>
          </DialogClose>
        </>
      }
    />
  );
}

function MisVehiculosDemo({ unidad, estado, enviado, rol = "vive" }: { unidad: string; estado: string; enviado?: string; rol?: Rol }) {
  const offline = estado === "sin-conexion";
  // Los vehículos salen del almacén de la demo: lo que aprueba o rechaza la administradora se ve aquí.
  const { vehiculos } = useDemo();
  // Lo más reciente arriba: lo registrado en la demo entra al principio del almacén.
  const lista = estado === "vacio" ? [] : vehiculosDeUnidad(unidad, vehiculos);

  const [baja, setBaja] = useState<VehiculoAdmin | null>(null);
  const [trabajando, setTrabajando] = useState(false);
  const [avisoAccion, setAviso] = useState<string | null>(null);
  const recien = enviado ? vehiculoPorId(enviado, lista) : undefined;
  const aviso = avisoAccion ?? (recien ? `Enviamos ${recien.placa} a la administración. Te avisamos cuando lo revise.` : null);

  // E4: sin conexión, las acciones que escriben quedan deshabilitadas.
  const registrar = offline ? (
    <Button icon={Plus} disabled block>
      Registrar vehículo
    </Button>
  ) : (
    <ButtonLink href="/residente/vehiculos/nuevo" icon={Plus} block>
      Registrar vehículo
    </ButtonLink>
  );

  const columnas: Column<VehiculoAdmin>[] = [
    { key: "placa", header: "Placa", mobile: "title", iconFor: (v) => iconoDeVehiculo(v.tipo), render: (v) => <span className="font-medium">{v.placa}</span> },
    {
      key: "estado",
      header: "Estado",
      mobile: "status",
      render: (v) => textoEstado[v.estado],
    },
    { key: "vehiculo", header: "Vehículo", iconFor: (v) => iconoDeVehiculo(v.tipo), render: (v) => `${textoTipo[v.tipo]} ${v.marca}, ${v.color.toLowerCase()}` },
    { key: "nota", header: "Qué sigue", render: (v) => <span className="text-text-secondary">{v.estado === "rechazado" && v.motivoRechazo ? `${v.motivoRechazo}.` : ayuda[v.estado]}</span> },
  ];

  function darDeBaja() {
    setTrabajando(true);
    setTimeout(() => {
      setTrabajando(false);
      const pendiente = baja!.estado === "por_aprobar";
      // Retirar borra la solicitud; dar de baja la deja en el historial. Portería deja de verlo autorizado.
      actualizarDemo((d) => ({
        ...d,
        vehiculos: pendiente ? d.vehiculos.filter((v) => v.id !== baja!.id) : d.vehiculos.map((v) => (v.id === baja!.id ? { ...v, estado: "dado_de_baja" } : v)),
      }));
      setAviso(pendiente ? `Retiraste la solicitud de ${baja!.placa}.` : `${baja!.placa} quedó dado de baja. Portería ya no lo ve como autorizado.`);
      setBaja(null);
    }, 800);
  }

  // E6: el propietario que no vive en la unidad no registra vehículos (F6).
  if (!viveAhi(rol))
    return (
      <>
        <PageTitle title="Mis vehículos" description={`Unidad ${unidad}`} />
        <SinAccesoRol titulo="Solo quien vive en la unidad registra vehículos" />
      </>
    );

  return (
    <>
      <PageTitle title="Mis vehículos" description={`Unidad ${unidad}`} aside={lista.length > 0 && estado !== "error" && estado !== "tiempo-agotado" ? registrar : undefined} />
      {offline && <SinConexion />}
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}
      {estado === "tiempo-agotado" ? (
        <TiempoAgotado reintentar={`/residente/vehiculos?unidad=${unidad}`} />
      ) : estado === "error" ? (
        <Banner tone="error" action={<ButtonLink href={`/residente/vehiculos?unidad=${unidad}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
          No se pudieron cargar tus vehículos. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <DataTable layout="cards"
          caption="Mis vehículos"
          columns={columnas}
          rows={lista}
          loading={estado === "cargando"}
          rowKey={(v) => v.id}
          actions={(v) =>
            offline ? null : v.estado === "rechazado" ? (
              <ButtonLink href={`/residente/vehiculos/nuevo?id=${v.id}`} size="sm" variant="ghost" icon={PencilSimple}>
                Corregir <span className="sr-only">{v.placa}</span>
              </ButtonLink>
            ) : v.estado === "dado_de_baja" ? null : (
              <div className="flex flex-wrap gap-2">
                <ButtonLink href={`/residente/vehiculos/nuevo?id=${v.id}`} size="sm" variant="ghost" icon={PencilSimple}>
                  Editar <span className="sr-only">{v.placa}</span>
                </ButtonLink>
                <Button size="sm" variant="ghost" onClick={() => setBaja(v)}>
                  {v.estado === "por_aprobar" ? "Retirar" : "Dar de baja"} <span className="sr-only">{v.placa}</span>
                </Button>
              </div>
            )
          }
          empty={<EmptyState title="Aún no registras vehículos" description="Regístralo para que portería lo reconozca al llegar." action={registrar} />}
        />
      )}

      <ConfirmarBaja
        vehiculo={baja && { placa: baja.placa, pendiente: baja.estado === "por_aprobar" }}
        trabajando={trabajando}
        onConfirm={darDeBaja}
        onClose={() => setBaja(null)}
      />
    </>
  );
}
