import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../../_wireframes/States";
import { NuevoVisitante } from "./NuevoVisitante";

export const metadata = { title: "Registrar visitante | Rexi" };

const path = "/residente/visitantes/nuevo";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="residente"
      current="/residente/visitantes"
      back="/residente/visitantes"
      states={
        <StateBar
          path={path}
          current={estado}
          options={[
            { value: "normal", label: "Formulario" },
            { value: "documento", label: "Conjunto pide documento" },
            { value: "bloqueado", label: "Bloqueado por mora" },
            { value: "validacion", label: "Mora con comprobante en validación" },
            { value: "otro-dia", label: "Cupos para otro día" },
            { value: "sin-cupos", label: "Sin cupos" },
            { value: "error", label: "Error al guardar" },
          ]}
        />
      }
    >
      <PageTitle title="Registrar visitante" description="Le compartes un QR y entra sin esperar en portería." />
      <NuevoVisitante key={estado} estado={estado} />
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
