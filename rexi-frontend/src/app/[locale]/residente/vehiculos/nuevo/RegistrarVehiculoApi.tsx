"use client";

import { useRouter } from "@/i18n/navigation";
import { PageTitle } from "@/app/_wireframes/Shell";
import { Skeleton } from "@/components/ui/DataTable";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyVehicles, useRegisterVehicle, useUpdateVehicle } from "@/modules/security/hooks/useVehicles";
import { unitLabel } from "@/modules/residential/types";
import type { Vehicle } from "@/modules/security/types";
import type { ApiError } from "@/types/api";
import { SinAccesoRol } from "../../rol";
import type { VehiculoAdmin } from "../../../administradora/vehiculos/datos";
import { aEstado, aTipo } from "../MisVehiculosApi";
import { Formulario, type ResultadoGuardar, type VehiculoNuevo } from "./RegistrarVehiculo";

/** Lo que el formulario del prototipo necesita del vehículo a corregir o editar. */
function comoPrototipo(v: Vehicle, unidad: string): VehiculoAdmin {
  return {
    id: v.id,
    unidadId: unidad,
    residenteId: "",
    tipo: aTipo[v.type],
    placa: v.plate,
    marca: v.brand,
    color: v.color,
    estado: aEstado[v.status],
    motivoRechazo: v.rejectionReason ?? undefined,
    alertas: [],
    registrado: v.registeredAt.slice(0, 10),
    titular: "",
    origen: "residente",
  };
}

const aApi = (v: VehiculoNuevo) => ({
  type: v.tipo === "carro" ? ("car" as const) : ("motorcycle" as const),
  plate: v.placa,
  brand: v.marca,
  color: v.color,
  otherFormat: v.otroFormato,
});

/**
 * C3 Registrar vehículo contra la API (CU-1.03.01) y, con `id`, corregir un rechazado o editar uno (CU-1.03.03 y .04).
 * La placa repetida y la foto nueva obligatoria las decide la API.
 */
export function RegistrarVehiculoApi({ id }: { id?: string }) {
  const router = useRouter();
  const listo = useRequireSession();
  const q = useMyVehicles(listo);
  const registrar = useRegisterVehicle();
  const actualizar = useUpdateVehicle(id ?? "");
  const unidad = q.data ? unitLabel(q.data) : "";
  const encontrado = id ? q.data?.vehicles.find((v) => v.id === id) : undefined;
  const actual = encontrado ? comoPrototipo(encontrado, unidad) : undefined;

  if ((q.error as ApiError | null)?.status === 403) return <SinAccesoRol titulo="Solo quien vive en la unidad registra vehículos" volver="/residente/inicio" />;
  if (id && !q.data)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-8 w-1/3" />
        <Skeleton className="h-64 w-full rounded-lg" />
      </div>
    );

  const guardar = (v: VehiculoNuevo): Promise<ResultadoGuardar> =>
    (actual ? actualizar.mutateAsync({ ...aApi(v), card: v.tarjeta }) : registrar.mutateAsync({ ...aApi(v), card: v.tarjeta! }))
      .then((r) => {
        router.push(`/residente/vehiculos?enviado=${r.id}`);
        return "ok" as const;
      })
      .catch((e: ApiError) => (e?.status === 409 ? ("placa-repetida" as const) : ("fallo" as const)));

  return (
    <>
      <PageTitle
        title={actual ? `${actual.estado === "rechazado" ? "Corregir" : "Editar"} ${actual.placa}` : "Registrar vehículo"}
        description={unidad ? `Unidad ${unidad}` : undefined}
      />
      <Formulario key={actual?.id ?? "nuevo"} unidad={unidad} actual={actual} estado="normal" vehiculos={[]} guardar={guardar} />
    </>
  );
}
