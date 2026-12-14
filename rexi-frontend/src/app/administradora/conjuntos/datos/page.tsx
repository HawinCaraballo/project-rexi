import { Suspense } from "react";
import { conjunto } from "@/data";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, tiempoAgotado, type SearchParams } from "../../../_wireframes/States";
import { NuevoConjunto } from "../nuevo/NuevoConjunto";

export const metadata = { title: "Datos del conjunto | Rexi" };

const path = "/administradora/conjuntos/datos";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/estructura"
      back="/administradora/estructura"
      states={
        <StateBar
          path={path}
          current={estado}
          options={[
            { value: "normal", label: "Formulario" },
            { value: "error", label: "Error al guardar" },
            { value: "cargando", label: "Cargando" },
            { value: "presupuesto-cambiado", label: "Presupuesto cambiado" },
            tiempoAgotado,
          ]}
        />
      }
    >
      <PageTitle title="Datos del conjunto" description="El presupuesto anual se usa para calcular las cuotas por coeficiente." />
      <NuevoConjunto key={estado} estado={estado} actual={conjunto} />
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
