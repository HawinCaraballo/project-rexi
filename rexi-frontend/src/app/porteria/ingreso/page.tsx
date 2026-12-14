import { Suspense } from "react";
import { Shell } from "../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../_wireframes/States";
import { Ingreso } from "./Ingreso";

export const metadata = { title: "Ingreso a portería | Rexi" };

const path = "/porteria/ingreso";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const escenario = param(p, "escenario") ?? "normal";
  return (
    <Shell
      surface="porteria-acceso"
      current={path}
      states={
        <StateBar
          path={path}
          current={escenario}
          name="escenario"
          label="Escenario"
          options={[
            { value: "normal", label: "Ingreso normal" },
            { value: "primer-ingreso", label: "Primer ingreso con PIN temporal" },
            { value: "turno-abierto", label: "Turno anterior sin cerrar" },
            { value: "sin-conexion", label: "Sin conexión" },
          ]}
        />
      }
    >
      <Ingreso key={escenario} escenario={escenario} cerrado={param(p, "cerrado") === "1"} />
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
