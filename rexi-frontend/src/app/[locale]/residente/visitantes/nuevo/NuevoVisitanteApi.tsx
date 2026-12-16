"use client";

import { useState } from "react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/DataTable";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useCreateVisit, useVisitorRules } from "@/modules/visitors/hooks/useVisits";
import { VISITORS_BLOCKED } from "@/modules/visitors/types";
import type { ApiError } from "@/types/api";
import { SinAccesoRol } from "../../rol";
import { enBogota, hoyBogota } from "../visitas-api";
import { FormularioVisitante } from "./NuevoVisitante";

/**
 * C4 Registrar visitante contra la API (CU-1.04.01 y .02). Las reglas del conjunto, los cupos libres y el bloqueo por
 * mora (CU-1.04.03, E09) vienen de la API. Si el bloqueo empieza mientras llena el formulario, se recargan las reglas.
 */
export function NuevoVisitanteApi() {
  const listo = useRequireSession();
  const reglas = useVisitorRules(listo);
  const crear = useCreateVisit();
  const [ahora] = useState(() => ({ hoy: hoyBogota(), hora: enBogota(Date.now()).slice(11, 16) }));

  if ((reglas.error as ApiError | null)?.status === 403) return <SinAccesoRol titulo="Solo quien vive en la unidad registra visitantes" volver="/residente/inicio" />;
  if (reglas.isError && !reglas.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void reglas.refetch()}>Reintentar</Button>}>
        No pudimos cargar tus visitantes. Revisa tu conexión e intenta de nuevo.
      </Banner>
    );
  if (!reglas.data)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-40 w-full rounded-lg" />
        <Skeleton className="h-64 w-full rounded-lg" />
      </div>
    );

  return (
    <FormularioVisitante
      key={reglas.data.blockedByArrears ? "bloqueado" : "normal"}
      estado={reglas.data.blockedByArrears ? "bloqueado" : reglas.data.arrearsSuspended ? "validacion" : "normal"}
      api={{
        hoy: ahora.hoy,
        ahoraHora: ahora.hora,
        reglas: reglas.data,
        guardar: (v) =>
          crear.mutateAsync(v).then(
            (r) => ({ id: r.id }),
            (e: ApiError & { code?: string }) => {
              if (e.status === 409 && e.code === VISITORS_BLOCKED) void reglas.refetch();
              return e;
            },
          ),
      }}
    />
  );
}
