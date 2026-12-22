import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { Avisos } from "./Avisos";
import { Buscar, ResumenTurno } from "./Buscar";

export const metadata = { title: "Portería | Rexi" };

const path = "/porteria";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="porteria"
      current={path}
      states={
        <StateBar
          path={path}
          current={estado}
          options={[
            { value: "normal", label: "Normal" },
            { value: "cargando", label: "Buscando" },
            { value: "sin-cupo", label: "Sin cupo de visitantes" },
            { value: "mora", label: "Reglas de mora encendidas" },
            { value: "por-unidad", label: "Buscar por unidad" },
            { value: "placa-misma-unidad", label: "Placa de visita de la misma unidad" },
            { value: "corregir", label: "Corregir un registro" },
            { value: "tiempo-agotado", label: "Tiempo agotado" },
            { value: "sin-conexion", label: "Sin conexión" },
            { value: "sincronizado", label: "Volvió la conexión" },
          ]}
        />
      }
    >
      <h1 className="sr-only">Buscar en portería</h1>
      <Buscar key={estado} estado={estado} />
      <Avisos />
      {/* Dirección B: lectura rápida del turno en una sola franja (sin tarjetas iguales en fila). */}
      <ResumenTurno />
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
