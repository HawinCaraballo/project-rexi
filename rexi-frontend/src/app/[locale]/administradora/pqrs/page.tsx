import { Suspense } from "react";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { PLAZO_HABILES } from "../../residente/pqrs/datos";
import { Bandeja } from "./Bandeja";

export const metadata = { title: "PQRS | Rexi" };

const path = "/administradora/pqrs";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, tiempoAgotado]} />}>
      <PageTitle title="PQRS" description={`Plazo de respuesta: ${PLAZO_HABILES} días hábiles desde que se radica. Solo las ven el residente y la administración.`} />
      <Bandeja key={estado} estado={estado} />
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
