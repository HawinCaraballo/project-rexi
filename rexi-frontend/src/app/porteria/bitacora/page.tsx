import { Suspense } from "react";
import { PageTitle, Shell } from "../../_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "../../_wireframes/States";
import { deTurno } from "../../administradora/porteria/datos";
import { Bitacora } from "./Bitacora";

export const metadata = { title: "Bitácora | Rexi" };

const path = "/porteria/bitacora";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="porteria" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, { ...sinConexion, label: "Pendientes por sincronizar" }, tiempoAgotado]} />}>
      <PageTitle title="Bitácora del turno" description={`Turno de ${deTurno.nombre.split(" ").slice(0, 2).join(" ")} desde las 6:00. No se puede editar ni borrar.`} />
      <Bitacora key={estado} estado={estado} />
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
