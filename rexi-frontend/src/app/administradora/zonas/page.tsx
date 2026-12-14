import { Suspense } from "react";
import { Plus } from "@phosphor-icons/react/ssr";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { PageTitle, Shell } from "../../_wireframes/Shell";
import { StateBar, baseStates, errorAccion, param, tiempoAgotado, type SearchParams } from "../../_wireframes/States";
import { Zonas } from "./Zonas";

export const metadata = { title: "Zonas comunes | Rexi" };

const path = "/administradora/zonas";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current="/administradora/reservas" back="/administradora/reservas" states={<StateBar path={path} current={estado} options={[...baseStates, tiempoAgotado, errorAccion]} />}>
      <PageTitle title="Zonas comunes" description="Horarios y reglas de cada zona. Sin cobro." aside={<ButtonLink href="/administradora/zonas/editar?id=nueva" icon={Plus}>Agregar zona</ButtonLink>} />
      <Zonas key={estado} estado={estado} guardada={param(p, "guardada") === "1"} />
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
