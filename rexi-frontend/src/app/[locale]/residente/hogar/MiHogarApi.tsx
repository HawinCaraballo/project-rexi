"use client";

import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useRouter } from "@/i18n/navigation";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Select } from "@/components/ui/Field";
import { Skeleton } from "@/components/ui/DataTable";
import { PageTitle } from "@/app/_wireframes/Shell";
import { homeService } from "@/modules/residential/services/homeService";
import type { ApiError } from "@/types/api";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { VistaHogar, type ApiHogar } from "./MiHogar";

/** C6 Mi hogar contra la API (CU-1.06.07 a .10). `?unidad=<id>` elige entre las unidades del residente. */
export function MiHogarApi({ invitado, unidad }: { invitado?: string; unidad?: string }) {
  const listo = useRequireSession();
  const router = useRouter();
  const qc = useQueryClient();
  const q = useQuery({ queryKey: ["my-home", unidad ?? null], queryFn: () => homeService.get(unidad), enabled: listo });

  if (q.isError)
    return (
      <>
        <PageTitle title="Mi hogar" />
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
          No pudimos cargar tu hogar. Revisa tu conexión e intenta de nuevo.
        </Banner>
      </>
    );
  const h = q.data;
  if (!h)
    return (
      <>
        <PageTitle title="Mi hogar" />
        <div aria-busy="true" className="flex flex-col gap-4">
          <span className="sr-only">Cargando</span>
          <Skeleton className="h-24 w-full rounded-lg" />
          <Skeleton className="h-24 w-full rounded-lg" />
        </div>
      </>
    );

  const u = h.unitId;
  const recargar = () => void qc.invalidateQueries({ queryKey: ["my-home"] });
  const ok = <T,>(p: Promise<T>) => p.then(() => (recargar(), true), () => false);
  const api: ApiHogar = {
    agregar: (p) =>
      homeService.addFamily(u, p.nombre, p.documento).then(
        (m) => (recargar(), { id: m.id, nombre: m.name, documento: m.document }),
        (e: ApiError) => (e.status === 422 && e.errors?.document ? { documento: e.errors.document[0] } : "error"),
      ),
    quitar: (p) => ok(homeService.removeFamily(u, p.id!)),
    restaurar: (p) => ok(homeService.restoreFamily(u, p.id!)),
    extender: (fin) =>
      homeService.extend(u, fin).then(
        () => (recargar(), undefined),
        (e: ApiError) => (e.status === 422 ? (e.errors?.end?.[0] ?? e.title) : "error"),
      ),
    retirar: () => ok(homeService.retire(u)),
    reenviar: () => ok(homeService.resend(u)),
  };

  return (
    <>
      <PageTitle
        title="Mi hogar"
        description={`Unidad ${h.unit}`}
        aside={
          h.units.length > 1 ? (
            <Select label="Unidad" value={u} onChange={(e) => router.push(`/residente/hogar?unidad=${e.target.value}`)} className="tablet:w-filter">
              {h.units.map((x) => (
                <option key={x.id} value={x.id}>
                  {x.label}
                </option>
              ))}
            </Select>
          ) : undefined
        }
      />
      <VistaHogar
        key={u}
        escenario={h.relation === "tenant" ? "arrendatario" : h.livesInUnit ? "vive" : "arrienda"}
        estado="normal"
        invitado={invitado}
        datos={{
          esPropietario: h.relation === "owner",
          vive: h.livesInUnit,
          familia: h.family.map((m) => ({ id: m.id, nombre: m.name, documento: m.document })),
          arrendatario: h.tenant ? { nombre: h.tenant.name, correo: h.tenant.email, finContrato: h.tenant.contractEnd ?? "", activo: h.tenant.activated } : undefined,
          finPropio: h.contractEnd ?? undefined,
        }}
        api={api}
      />
    </>
  );
}
