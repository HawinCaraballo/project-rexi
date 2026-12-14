import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, baseStates, errorAccion, param, tiempoAgotado, type SearchParams } from "../../../_wireframes/States";
import { GenerarCuotas } from "./GenerarCuotas";

export const metadata = { title: "Generar cuotas | Rexi" };

const path = "/administradora/cuotas/generar";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, { value: "unidad-nueva", label: "Unidad nueva en Diciembre" }, { value: "bloqueado", label: "Estructura incompleta" }, { value: "presupuesto-cambiado", label: "Presupuesto cambiado" }, tiempoAgotado, errorAccion, { value: "sin-respuesta-generar", label: "Sin respuesta al generar" }, { value: "sin-respuesta-enviar", label: "Sin respuesta al enviar" }, { value: "enviando", label: "Enviando recibos" }]} />}>
      <PageTitle title="Generar cuotas" description="Primero se generan como borrador. Los recibos se envían en un paso aparte." />
      <GenerarCuotas key={estado} estado={estado} />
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
