"use client";

import { useState } from "react";
import { useRouter } from "@/i18n/navigation";
import { Banner } from "@/components/ui/Banner";
import { Skeleton } from "@/components/ui/DataTable";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { useCreateOwner, useResidentUnits } from "@/modules/residential/hooks/useResidents";
import { residentService } from "@/modules/residential/services/residentService";
import type { ApiError } from "@/types/api";
import { FormularioPropietario, type Campo, type Errores, type ModoApi } from "./NuevoPropietario";

/** Campo de la API ↔ campo del formulario. */
const campos: Record<string, Campo> = { name: "nombre", document: "documento", phone: "celular", email: "correo", unitIds: "unidades" };

/** A3 Nuevo propietario contra la API (CU-1.06.02). */
export function NuevoPropietarioApi() {
  const router = useRouter();
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const activo = listo ? complexId : null;
  const unidades = useResidentUnits(activo);
  const crear = useCreateOwner(activo);
  // Misma llave en cada reintento de este formulario: el servidor no repite al propietario (CU-1.00.08).
  const [requestId] = useState(() => crypto.randomUUID());

  if (unidades.isError)
    return <Banner tone="error">No pudimos cargar las unidades. Revisa la conexión e intenta de nuevo.</Banner>;
  if (!unidades.data)
    return (
      <div aria-busy="true" className="flex flex-col gap-4">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-12 w-full" />
        <Skeleton className="h-12 w-2/3" />
      </div>
    );

  const porId = new Map(unidades.data.map((u) => [u.id, u]));
  const api: ModoApi = {
    opciones: unidades.data.map((u) => ({ value: u.id, label: u.label, hint: u.owner ? `Hoy: ${u.owner}` : undefined })),
    etiqueta: (u) => porId.get(u)?.label ?? u,
    dueno: (u) => porId.get(u)?.owner ?? undefined,
    buscar: async (correo) => {
      const m = await residentService.byEmail(activo!, correo);
      return m ? { nombre: m.name, unidad: m.unit } : undefined;
    },
    guardar: async (d) => {
      try {
        const r = await crear.mutateAsync({ requestId, name: d.nombre, document: d.documento, phone: d.celular, email: d.correo, noEmail: d.correo === null, unitIds: d.unidades, livesInUnit: d.vive });
        if (r.outcome === "invited") router.push("/administradora/residentes?enviada=1");
        else if (r.outcome === "noAccount") router.push(`/administradora/residentes/ficha?id=${r.residentId}&creado=1`);
        else router.push(`/administradora/residentes/ficha?id=${r.residentId}&agregada=${r.units.join(",")}`);
        return undefined;
      } catch (e) {
        const err = e as ApiError;
        if (err.status === 0) return "incierto";
        if (err.status === 422 && err.errors) {
          const errores: Errores = {};
          for (const [k, v] of Object.entries(err.errors)) if (campos[k]) errores[campos[k]] = v[0];
          return errores;
        }
        return "error";
      }
    },
  };
  return <FormularioPropietario estado="normal" api={api} />;
}
