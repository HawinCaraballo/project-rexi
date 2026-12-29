import { Suspense } from "react";
import { Plus } from "@phosphor-icons/react/ssr";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { Porteria } from "./Porteria";

export const metadata = { title: "Portería | Rexi" };

const path = "/administradora/porteria";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, tiempoAgotado]} />}>
      <PageTitle
        title="Portería"
        description="Cada vigilante ingresa con su correo o con su usuario y PIN. Todo lo que registra queda a su nombre."
        aside={<ButtonLink href="/administradora/usuarios/nuevo?rol=guard" icon={Plus}>Nuevo vigilante</ButtonLink>}
      />
      <Porteria key={estado} estado={estado} />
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
