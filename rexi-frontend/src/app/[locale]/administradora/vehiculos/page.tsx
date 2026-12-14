import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, errorAccion, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { Vehiculos } from "./Vehiculos";

export const metadata = { title: "Vehículos | Rexi" };

const path = "/administradora/vehiculos";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[
        ...baseStates.map((o) => (o.value === "vacio" ? { ...o, label: "Nada por aprobar" } : o)),
        tiempoAgotado,
        { ...errorAccion, label: "Lote con fallas" },
        { value: "tiempo-agotado-lote", label: "Tiempo agotado al aprobar" },
      ]} />}>
      <Vehiculos key={estado} estado={estado} />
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
