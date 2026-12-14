import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../../_wireframes/States";
import { NuevoVigilante } from "./NuevoVigilante";

export const metadata = { title: "Nuevo vigilante | Rexi" };

const path = "/administradora/porteria/nuevo";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/porteria"
      back="/administradora/porteria"
      states={<StateBar path={path} current={estado} options={[{ value: "normal", label: "Vacío" }, { value: "error", label: "Error al guardar" }, { value: "tiempo-agotado", label: "Tiempo agotado al crear" }]} />}
    >
      <PageTitle title="Nuevo vigilante" description="Ingresa con usuario y PIN, sin correo." />
      <NuevoVigilante key={estado} estado={estado} />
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
