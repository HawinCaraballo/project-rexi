import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../../_wireframes/States";
import { NuevoPropietario } from "./NuevoPropietario";

export const metadata = { title: "Nuevo propietario | Rexi" };

const path = "/administradora/residentes/nuevo";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/residentes"
      back="/administradora/residentes"
      states={<StateBar path={path} current={estado} options={[{ value: "normal", label: "Formulario" }, { value: "error", label: "Error al guardar" }, { value: "tiempo-agotado", label: "Tiempo agotado al invitar" }]} />}
    >
      <PageTitle title="Nuevo propietario" description="Le enviamos una invitación por correo para que active su cuenta." />
      <NuevoPropietario key={estado} estado={estado} />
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
