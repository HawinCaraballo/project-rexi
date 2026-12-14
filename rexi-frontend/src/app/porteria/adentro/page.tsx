import { Suspense } from "react";
import { PageTitle, Shell } from "../../_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "../../_wireframes/States";
import { Adentro } from "./Adentro";

export const metadata = { title: "En el conjunto ahora | Rexi" };

const path = "/porteria/adentro";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="porteria" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, sinConexion, tiempoAgotado]} />}>
      <PageTitle title="En el conjunto ahora" description="Para el cambio de turno: quién está adentro y qué visitas vencieron." />
      <Adentro key={estado} estado={estado} />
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
