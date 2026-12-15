"use client";

import { useState } from "react";
import { CheckCircle, PencilSimple, Plus } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { iconoDeVehiculo } from "@/components/ui/iconos";
import { PageTitle } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyVehicles, useRemoveVehicle } from "@/modules/security/hooks/useVehicles";
import type { Vehicle, VehicleStatus } from "@/modules/security/types";
import { unitLabel } from "@/modules/residential/types";
import { textoEstado, textoTipo } from "../../administradora/vehiculos/datos";
import type { ApiError } from "@/types/api";
import { SinAccesoRol } from "../rol";
import { ConfirmarBaja, ayuda } from "./MisVehiculos";

/** Estado de la API → estado del prototipo (textos y ayuda). */
export const aEstado: Record<VehicleStatus, keyof typeof textoEstado> = {
  pendingApproval: "por_aprobar",
  approved: "aprobado",
  rejected: "rechazado",
  deactivated: "dado_de_baja",
};
export const aTipo = { car: "carro", motorcycle: "moto" } as const;

const columnas: Column<Vehicle>[] = [
  { key: "placa", header: "Placa", mobile: "title", iconFor: (v) => iconoDeVehiculo(aTipo[v.type]), render: (v) => <span className="font-medium">{v.plate}</span> },
  { key: "estado", header: "Estado", mobile: "status", render: (v) => textoEstado[aEstado[v.status]] },
  { key: "vehiculo", header: "Vehículo", iconFor: (v) => iconoDeVehiculo(aTipo[v.type]), render: (v) => `${textoTipo[aTipo[v.type]]} ${v.brand}, ${v.color.toLowerCase()}` },
  {
    key: "nota",
    header: "Qué sigue",
    render: (v) => <span className="text-text-secondary">{v.status === "rejected" && v.rejectionReason ? `${v.rejectionReason}.` : ayuda[aEstado[v.status]]}</span>,
  },
];

/** C3 Mis vehículos contra la API (CU-1.03.02 y .05). `enviado`: id del vehículo recién registrado. */
export function MisVehiculosApi({ enviado }: { enviado?: string }) {
  const listo = useRequireSession();
  const q = useMyVehicles(listo);
  const quitar = useRemoveVehicle();
  const [baja, setBaja] = useState<Vehicle | null>(null);
  const [avisoAccion, setAviso] = useState<string | null>(null);
  const [falloBaja, setFalloBaja] = useState(false);
  const lista = q.data?.vehicles ?? [];
  // Solo lo que quedó por aprobar: editar únicamente el color o la marca no lo manda a revisión.
  const recien = enviado ? lista.find((v) => v.id === enviado && v.status === "pendingApproval") : undefined;
  const aviso = avisoAccion ?? (recien ? `Enviamos ${recien.plate} a la administración. Te avisamos cuando lo revise.` : null);
  const unidad = q.data ? unitLabel(q.data) : "";

  const registrar = (
    <ButtonLink href="/residente/vehiculos/nuevo" icon={Plus} block>
      Registrar vehículo
    </ButtonLink>
  );

  // Dato pendiente: el propietario que no vive en la unidad (F6) aún no se distingue en la API; hoy todos registran.
  // E6: el propietario que no vive en la unidad no registra vehículos (F6); la API responde 403.
  if ((q.error as ApiError | null)?.status === 403)
    return (
      <>
        <PageTitle title="Mis vehículos" />
        <SinAccesoRol titulo="Solo quien vive en la unidad registra vehículos" volver="/residente/inicio" />
      </>
    );

  return (
    <>
      <PageTitle title="Mis vehículos" description={unidad ? `Unidad ${unidad}` : undefined} aside={lista.length > 0 ? registrar : undefined} />
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}
      {falloBaja && <Banner tone="error" live>No pudimos guardar el cambio. Revisa tu conexión e intenta de nuevo.</Banner>}
      {q.isError ? (
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => q.refetch()}>Reintentar</Button>}>
          No se pudieron cargar tus vehículos. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <DataTable
          layout="cards"
          caption="Mis vehículos"
          columns={columnas}
          rows={lista}
          loading={!q.data}
          rowKey={(v) => v.id}
          actions={(v) =>
            v.status === "rejected" ? (
              <ButtonLink href={`/residente/vehiculos/nuevo?id=${v.id}`} size="sm" variant="ghost" icon={PencilSimple}>
                Corregir <span className="sr-only">{v.plate}</span>
              </ButtonLink>
            ) : v.status === "deactivated" ? null : (
              <div className="flex flex-wrap gap-2">
                <ButtonLink href={`/residente/vehiculos/nuevo?id=${v.id}`} size="sm" variant="ghost" icon={PencilSimple}>
                  Editar <span className="sr-only">{v.plate}</span>
                </ButtonLink>
                <Button size="sm" variant="ghost" onClick={() => setBaja(v)}>
                  {v.status === "pendingApproval" ? "Retirar" : "Dar de baja"} <span className="sr-only">{v.plate}</span>
                </Button>
              </div>
            )
          }
          empty={<EmptyState title="Aún no registras vehículos" description="Regístralo para que portería lo reconozca al llegar." action={registrar} />}
        />
      )}

      <ConfirmarBaja
        vehiculo={baja && { placa: baja.plate, pendiente: baja.status === "pendingApproval" }}
        trabajando={quitar.isPending}
        onClose={() => setBaja(null)}
        onConfirm={() => {
          const v = baja!;
          const pendiente = v.status === "pendingApproval";
          setFalloBaja(false);
          quitar.mutate(
            { id: v.id, pending: pendiente },
            {
              onSuccess: () => setAviso(pendiente ? `Retiraste la solicitud de ${v.plate}.` : `${v.plate} quedó dado de baja. Portería ya no lo ve como autorizado.`),
              onError: () => setFalloBaja(true),
              onSettled: () => setBaja(null),
            },
          );
        }}
      />
    </>
  );
}
