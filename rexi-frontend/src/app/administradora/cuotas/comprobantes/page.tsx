import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, baseStates, errorAccion, muchos, param, tiempoAgotado, type SearchParams } from "../../../_wireframes/States";
import { Comprobantes } from "./Comprobantes";

export const metadata = { title: "Comprobantes por validar | Rexi" };

const path = "/administradora/cuotas/comprobantes";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, muchos, tiempoAgotado, errorAccion]} />}>
      <PageTitle title="Comprobantes por validar" description="Compara cada comprobante con lo recibido en la cuenta del conjunto. Mientras está por validar, los bloqueos por mora de esa unidad quedan suspendidos." />
      <Comprobantes key={estado} estado={estado} />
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
