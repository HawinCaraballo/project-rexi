import { Suspense } from "react";
import { residentePrincipal } from "@/data";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, errorAccion, param, sinConexion, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { MiCuenta } from "./MiCuenta";
import { USE_DEMO_DATA } from "@/lib/constants";

export const metadata = { title: "Mi cuenta | Rexi" };

const path = "/residente/mi-cuenta";

/** Escenarios de los datos de ejemplo (escenarios.ts). */
const escenarios = [
  { value: "A-204", label: "Al día" },
  { value: "A-103", label: "Pendiente" },
  { value: "A-303", label: "En mora" },
  { value: "B-102", label: "En validación" },
  { value: "A-402", label: "Rechazado" },
  { value: "A-401", label: "Saldo a favor" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  const rol = param(p, "rol") === "arrendatario" ? "arrendatario" : "propietario";
  const unidad = escenarios.some((e) => e.value === param(p, "unidad")) ? param(p, "unidad")! : "A-103";
  return (
    <Shell
      surface="residente"
      current={path}
      states={
        <>
          <StateBar path={path} name="unidad" label="Escenario" current={unidad} options={escenarios} extra={rol === "arrendatario" ? { rol } : {}} />
          <StateBar path={path} name="rol" label="Rol" current={rol} extra={{ unidad }} options={[{ value: "propietario", label: "Propietario" }, { value: "arrendatario", label: "Arrendatario" }]} />
          <StateBar
            path={path}
            current={estado}
            extra={{ unidad, ...(rol === "arrendatario" ? { rol } : {}) }}
            options={[
              { value: "normal", label: "Con datos" },
              { value: "cargando", label: "Cargando" },
              { value: "vacio", label: "Sin cuotas" },
              { value: "anulado", label: "Pago anulado" },
              { value: "error", label: "Error" },
              errorAccion,
              sinConexion,
              tiempoAgotado,
            ]}
          />
        </>
      }
    >
      {/* Con API, la unidad la dice la propia cuenta. */}
      <PageTitle title="Mi cuenta" description={USE_DEMO_DATA ? `Unidad ${unidad} | ${residentePrincipal(unidad).nombre}` : undefined} />
      <MiCuenta key={`${unidad}-${estado}-${rol}`} unidad={unidad} estado={estado} arrendatario={rol === "arrendatario"} />
    </Shell>
  );
}

export default function Page(props: { searchParams: SearchParams }) {
  return (
    <Suspense>
      <Contenido {...props} />
    </Suspense>
  );
}
