import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { Conjuntos } from "./Conjuntos";

export const metadata = { title: "Mis conjuntos | Rexi" };

const path = "/administradora/conjuntos";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={baseStates.map((o) => (o.value === "vacio" ? { ...o, label: "Primer uso" } : o))} />}>
      <Conjuntos estado={estado} />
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
