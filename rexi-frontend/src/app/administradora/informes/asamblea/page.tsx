import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, tiempoAgotado, type SearchParams } from "../../../_wireframes/States";
import { Informe } from "./Informe";

export const metadata = { title: "Informe de asamblea | Rexi" };

const path = "/administradora/informes/asamblea";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current={path}
      states={
        <StateBar
          path={path}
          current={estado}
          options={[
            { value: "normal", label: "Con datos" },
            { value: "cargando", label: "Cargando" },
            { value: "sin-datos", label: "Conjunto nuevo" },
            { value: "error", label: "Error" },
            { value: "error-pdf", label: "Error al generar el PDF" },
            { value: "pdf-lento", label: "PDF lento" },
            tiempoAgotado,
          ]}
        />
      }
    >
      <PageTitle title="Informe de asamblea" description="Cifras agregadas del periodo para proyectar o imprimir. Sin datos personales." />
      <Informe key={estado} estado={estado} />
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
