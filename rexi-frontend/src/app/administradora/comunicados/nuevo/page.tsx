import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../../_wireframes/States";
import { comunicadoPorId } from "../datos";
import { NuevoComunicado } from "./NuevoComunicado";

export const metadata = { title: "Nuevo comunicado | Rexi" };

const path = "/administradora/comunicados/nuevo";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  // «Cargando» solo aplica al editar: sin id, se carga el primer comunicado.
  const base = comunicadoPorId(param(p, "id") ?? "") ?? (estado === "cargando" ? comunicadoPorId("com-1") : undefined);
  return (
    <Shell
      surface="administradora"
      current="/administradora/comunicados"
      back={base ? `/administradora/comunicados/detalle?id=${base.id}` : "/administradora/comunicados"}
      states={
        <StateBar
          path={path}
          current={estado}
          extra={base ? { id: base.id } : undefined}
          options={[
            { value: "normal", label: "Nuevo" },
            { value: "audiencia-vacia", label: "Nadie lo recibe" },
            { value: "adjunto-invalido", label: "Adjunto inválido" },
            { value: "cargando", label: "Cargando al editar" },
            { value: "error", label: "Error al publicar" },
            { value: "tiempo-agotado", label: "Tiempo agotado al publicar" },
          ]}
        />
      }
    >
      <PageTitle title={base ? "Editar comunicado" : "Nuevo comunicado"} />
      <NuevoComunicado key={`${base?.id}-${estado}`} base={base} estado={estado} />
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
