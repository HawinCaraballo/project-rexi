import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, sinConexion, type SearchParams } from "../../../_wireframes/States";
import { NuevaEncomienda } from "./NuevaEncomienda";

export const metadata = { title: "Registrar encomienda | Rexi" };

const path = "/porteria/encomiendas/nueva";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="porteria"
      current="/porteria/encomiendas"
      back="/porteria/encomiendas"
      states={<StateBar path={path} current={estado} options={[{ value: "normal", label: "Vacío" }, { value: "error", label: "Error al guardar" }, sinConexion]} />}
    >
      <PageTitle title="Registrar llegada" />
      <NuevaEncomienda key={estado} estado={estado} />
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
