import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { Encuestas } from "./Encuestas";

export const metadata = { title: "Encuestas | Rexi" };

const path = "/administradora/encuestas";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={baseStates} />}>
      <Encuestas />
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
