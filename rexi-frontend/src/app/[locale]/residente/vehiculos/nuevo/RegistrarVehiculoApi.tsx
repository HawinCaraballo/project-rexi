"use client";

import { useRouter } from "@/i18n/navigation";
import { PageTitle } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyVehicles, useRegisterVehicle } from "@/modules/security/hooks/useVehicles";
import { unitLabel } from "@/modules/residential/types";
import type { ApiError } from "@/types/api";
import { Formulario } from "./RegistrarVehiculo";

/** C3 Registrar vehículo contra la API (CU-1.03.01). La placa repetida la decide la API (409). */
export function RegistrarVehiculoApi() {
  const router = useRouter();
  const listo = useRequireSession();
  const q = useMyVehicles(listo);
  const registrar = useRegisterVehicle();
  const unidad = q.data ? unitLabel(q.data) : "";
  return (
    <>
      <PageTitle title="Registrar vehículo" description={unidad ? `Unidad ${unidad}` : undefined} />
      <Formulario
        unidad={unidad}
        estado="normal"
        vehiculos={[]}
        guardar={(v) =>
          registrar
            .mutateAsync({ type: v.tipo === "carro" ? "car" : "motorcycle", plate: v.placa, brand: v.marca, color: v.color, otherFormat: v.otroFormato, card: v.tarjeta })
            .then((r) => {
              router.push(`/residente/vehiculos?enviado=${r.id}`);
              return "ok" as const;
            })
            .catch((e: ApiError) => (e?.status === 409 ? ("placa-repetida" as const) : ("fallo" as const)))
        }
      />
    </>
  );
}
