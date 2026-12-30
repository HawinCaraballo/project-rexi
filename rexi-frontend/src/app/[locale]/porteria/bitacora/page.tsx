import { Suspense } from "react";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { Bitacora } from "./Bitacora";
import { DescripcionTurno } from "./DescripcionTurno";

export const metadata = { title: "Bitácora | Rexi" };

const path = "/porteria/bitacora";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="porteria" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, { ...sinConexion, label: "Pendientes por sincronizar" }, tiempoAgotado]} />}>
      <PageTitle title="Bitácora del turno" description={<DescripcionTurno />} />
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
