import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../../_wireframes/States";
import { NuevoConjunto } from "./NuevoConjunto";

export const metadata = { title: "Crear conjunto | Rexi" };

const path = "/administradora/conjuntos/nuevo";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/conjuntos"
      back="/administradora/conjuntos"
      states={
        <StateBar
          path={path}
          current={estado}
          options={[
            { value: "normal", label: "Formulario" },
            { value: "error", label: "Error al guardar" },
          ]}
        />
      }
    >
      <PageTitle title="Crear conjunto" />
      <NuevoConjunto key={estado} estado={estado} />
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
