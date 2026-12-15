"use client";

import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Skeleton } from "@/components/ui/DataTable";
import { PageTitle } from "@/app/_wireframes/Shell";
import { fechaConAnio } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { homeService } from "@/modules/residential/services/homeService";
import type { ApiError } from "@/types/api";
import { SinAccesoRol } from "../../rol";
import { FormularioArrendatario, type ApiInvitar, type Campo, type Errores } from "./InvitarArrendatario";

/** Campos de la API → campos del formulario. */
const campo: Record<string, Campo> = { name: "nombre", document: "documento", email: "correo", start: "inicio", end: "fin" };

/** C6 Invitar arrendatario contra la API (CU-1.06.08). */
export function InvitarArrendatarioApi({ unidad }: { unidad?: string }) {
  const listo = useRequireSession();
  const qc = useQueryClient();
  const q = useQuery({ queryKey: ["my-home", unidad ?? null], queryFn: () => homeService.get(unidad), enabled: listo });

  if (q.isError)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No pudimos cargar tu hogar. Revisa tu conexión e intenta de nuevo.
      </Banner>
    );
  const h = q.data;
  if (!h)
    return (
      <div aria-busy="true" className="flex flex-col gap-4">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-48 w-full rounded-lg" />
      </div>
    );

  const volver = unidad ? `/residente/hogar?unidad=${unidad}` : "/residente/hogar";
  const titulo = <PageTitle title="Invitar arrendatario" description={`Unidad ${h.unit}`} />;
  // E6: invitar arrendatarios es solo del propietario (F6).
  if (h.relation !== "owner")
    return (
      <>
        {titulo}
        <SinAccesoRol titulo="Solo el propietario invita arrendatarios" descripcion="Tu cuenta de arrendatario usa la unidad mientras dure tu contrato." volver="/residente/inicio" />
      </>
    );
  if (h.tenant)
    return (
      <>
        {titulo}
        <Banner tone="info" action={<ButtonLink href={volver} size="sm" variant="secondary">Ir a Mi hogar</ButtonLink>}>
          Tu unidad ya tiene arrendatario: {h.tenant.name}, hasta el {fechaConAnio(h.tenant.contractEnd ?? "")}. Para invitar a otro, primero retíralo en Mi hogar.
        </Banner>
      </>
    );

  const api: ApiInvitar = {
    invitar: (d) =>
      homeService.inviteTenant(h.unitId, { name: d.nombre, document: d.documento, email: d.correo, start: d.inicio, end: d.fin }).then(
        () => (void qc.invalidateQueries({ queryKey: ["my-home"] }), undefined),
        (e: ApiError) => {
          if (e.status !== 422 || !e.errors) return "error";
          const r: Errores = {};
          for (const [k, v] of Object.entries(e.errors)) if (campo[k]) r[campo[k]] = v[0];
          return Object.keys(r).length ? r : "error";
        },
      ),
    tieneCuenta: (correo) => homeService.hasAccount(h.unitId, correo),
  };
  return (
    <>
      {titulo}
      <FormularioArrendatario estado="normal" api={api} volver={volver} />
    </>
  );
}
