import { Suspense } from "react";
import { Plus } from "@phosphor-icons/react/ssr";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { PageTitle, Shell } from "../../_wireframes/Shell";
import { StateBar, baseStates, errorAccion, param, tiempoAgotado, type SearchParams } from "../../_wireframes/States";
import { Porteria } from "./Porteria";

export const metadata = { title: "Portería | Rexi" };

const path = "/administradora/porteria";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, tiempoAgotado, errorAccion]} />}>
      <PageTitle
        title="Portería"
        description="Cada vigilante ingresa con su usuario y PIN. Todo lo que registra queda a su nombre."
        aside={<ButtonLink href="/administradora/porteria/nuevo" icon={Plus}>Nuevo vigilante</ButtonLink>}
      />
      <Porteria key={estado} estado={estado} creado={param(p, "creado") === "1"} />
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
