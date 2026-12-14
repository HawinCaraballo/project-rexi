import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "../../../_wireframes/States";
import { Historial } from "./Historial";

export const metadata = { title: "Historial de reglas | Rexi" };

const path = "/administradora/reglas/historial";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current="/administradora/reglas" back="/administradora/reglas" states={<StateBar path={path} current={estado} options={baseStates} />}>
      <PageTitle title="Historial de reglas" description="Quién cambió cada regla y cuándo. No se puede editar ni borrar." />
      <Historial estado={estado} />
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
