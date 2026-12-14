import { Suspense } from "react";
import { residentePrincipal } from "@/data";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { MI_UNIDAD } from "../reservas/datos";
import { Comunicados } from "./Comunicados";

export const metadata = { title: "Comunicados | Rexi" };

const path = "/residente/comunicados";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="residente" current={path} back="/residente/mas" states={<StateBar path={path} current={estado} options={[...baseStates, sinConexion, tiempoAgotado]} />}>
      <PageTitle title="Comunicados" description="Para preguntar o reportar algo, usa PQRS." />
      <Comunicados key={estado} yo={residentePrincipal(MI_UNIDAD).id} estado={estado} />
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
