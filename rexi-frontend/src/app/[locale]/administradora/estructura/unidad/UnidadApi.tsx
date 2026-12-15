"use client";

import { NoExiste } from "@/components/ui/Estados";
import { Banner } from "@/components/ui/Banner";
import { Skeleton } from "@/components/ui/DataTable";
import { PageTitle } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId, useStructure, useUnit } from "@/modules/residential/hooks/useResidential";
import { unitLabel } from "@/modules/residential/types";
import { UnidadForm, type UnidadEditable } from "./UnidadForm";

/** A3 Unidad con datos reales: agregar (sin `id`) o editar (con el id de la API). */
export function UnidadApi({ id }: { id?: string }) {
  const listo = useRequireSession();
  const activo = useActiveComplexId();
  // La estructura trae las torres y el método de cuota; basta la primera página.
  const estructura = useStructure(listo ? activo.id : null, undefined, 1, 1);
  const unidad = useUnit(listo && id ? id : null);

  if (id && (unidad.error as { status?: number } | null)?.status === 404)
    return <NoExiste titulo="Esta unidad ya no existe" descripcion="Puede que el enlace sea viejo." volver="/administradora/estructura" etiqueta="Volver a la estructura" />;
  if (estructura.isError || unidad.isError) return <Banner tone="error">No se pudo cargar la unidad. Revisa la conexión e intenta de nuevo.</Banner>;
  if (!estructura.data || (id && !unidad.data))
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando la unidad</span>
        <Skeleton className="h-10 w-56" />
        <Skeleton className="h-64 w-full max-w-reading" />
      </div>
    );

  const u = unidad.data;
  const actual: UnidadEditable | undefined = u && {
    id: unitLabel(u),
    torreId: u.towerId,
    numero: u.number,
    piso: u.floor,
    areaM2: u.areaSqm,
    coeficiente: u.coefficient,
    coeficienteParqueadero: u.parkingCoefficient,
    coeficienteDeposito: u.storageCoefficient,
    parqueaderosAsignados: u.assignedParking,
    parqueaderos: u.parkingSlots,
    deposito: u.storage ?? undefined,
  };
  const s = estructura.data;
  return (
    <>
      <PageTitle title={actual ? `Editar unidad ${actual.id}` : "Agregar unidad"} />
      <UnidadForm
        key={u?.id ?? "nueva"}
        unidad={actual}
        estado="normal"
        api={{ complexId: s.complex.id, unitId: u?.id, torres: s.towers.map((t) => ({ id: t.id, nombre: t.name })), fija: s.complex.feeMethod === "fixed" }}
      />
    </>
  );
}
