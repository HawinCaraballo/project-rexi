"use client";

import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/DataTable";
import { PageTitle } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { residentService } from "@/modules/residential/services/residentService";
import type { ApiError } from "@/types/api";
import { FormularioCambio, type ApiCambio, type Campo, type DatosCambio, type Errores } from "./CambiarPropietario";

/** Campos de la API → campos del formulario. */
const campo: Record<string, Campo> = { saleDate: "fecha", name: "nombre", document: "documento", email: "correo", phone: "celular" };

/** A3 Cambiar propietario contra la API (CU-1.06.11). `unidadId` es el id de la unidad. */
export function CambiarPropietarioApi({ unidadId }: { unidadId: string }) {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const qc = useQueryClient();
  // Una llave por formulario: si la respuesta se pierde, el reintento no repite el cambio.
  const [requestId] = useState(() => crypto.randomUUID());
  const q = useQuery({
    queryKey: ["owner-change", complexId, unidadId],
    queryFn: () => residentService.ownerChange(complexId!, unidadId),
    enabled: listo && Boolean(complexId) && Boolean(unidadId),
  });

  if (q.isError)
    return (q.error as unknown as ApiError).status === 404 ? (
      <Banner tone="error">Esta unidad ya no existe. Búscala de nuevo en Residentes.</Banner>
    ) : (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No se pudo cargar la unidad. Revisa la conexión e intenta de nuevo.
      </Banner>
    );
  const i = q.data;
  if (!i)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-24 w-full rounded-lg" />
        <Skeleton className="h-64 w-full rounded-lg" />
      </div>
    );

  const datos: DatosCambio = {
    vendedor: { nombre: i.sellerName ?? "Sin propietario" },
    fichaHref: i.sellerId ? `/administradora/residentes/ficha?id=${i.sellerId}` : "/administradora/residentes",
    arrendatario: i.tenantName ?? undefined,
    otras: i.sellerOtherUnits,
    saldo: i.balanceDue,
  };
  const api: ApiCambio = {
    hoy: new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" }),
    comprador: async (correo) => (await residentService.byEmail(complexId!, correo))?.name,
    cambiar: async (n, sinCorreo) => {
      try {
        await residentService.changeOwner(complexId!, unidadId, {
          requestId, saleDate: n.fecha, name: n.nombre, document: n.documento, phone: n.celular, email: sinCorreo ? undefined : n.correo, noEmail: sinCorreo,
        });
        await qc.invalidateQueries({ queryKey: ["residents", complexId] });
        return undefined;
      } catch (e) {
        const err = e as ApiError;
        if (err.status === 0) return "incierto";
        if (!err.errors) return "error";
        const r: Errores = {};
        for (const [k, v] of Object.entries(err.errors)) if (campo[k]) r[campo[k]] = v[0];
        return Object.keys(r).length ? r : "error";
      }
    },
  };

  return (
    <>
      <PageTitle title={`Cambiar propietario de ${i.unit}`} description="Cuando se vende la unidad. El propietario actual pierde el acceso; la deuda y el historial quedan en la unidad." />
      <FormularioCambio unidad={i.unit} estado="normal" datos={datos} api={api} />
    </>
  );
}
