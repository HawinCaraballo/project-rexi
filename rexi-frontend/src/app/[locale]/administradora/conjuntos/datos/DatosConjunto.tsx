"use client";

import { conjunto } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId, useComplex } from "@/modules/residential/hooks/useResidential";
import { NuevoConjunto, type DatosConjunto as Datos } from "../nuevo/NuevoConjunto";

/** A1 Datos del conjunto: con la API carga el conjunto activo; sin ella, el de ejemplo. */
export function DatosConjunto({ estado }: { estado: string }) {
  if (USE_DEMO_DATA) return <NuevoConjunto key={estado} estado={estado} actual={conjunto} />;
  return <DatosApi />;
}

function DatosApi() {
  const activo = useActiveComplexId();
  const q = useComplex(useRequireSession() ? activo.id : null);
  if (q.isError) return <Banner tone="error">No se pudieron cargar los datos del conjunto. Revisa la conexión e intenta de nuevo.</Banner>;
  if (!q.data) return <NuevoConjunto estado="cargando" />;
  const c = q.data;
  const actual: Datos = {
    id: c.id,
    nombre: c.name,
    nit: c.nit,
    ciudad: c.city,
    direccion: c.address,
    metodoCuota: c.feeMethod === "fixed" ? "fija" : "coeficiente",
    diaLimitePago: c.paymentDeadlineDay,
    presupuestoAnual: c.feeMethod === "fixed" ? c.fixedMonthlyFee : c.annualBudget,
  };
  return <NuevoConjunto key={c.id} estado="normal" actual={actual} />;
}
