import { Suspense } from "react";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, errorAccion, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { Reservas } from "./Reservas";

export const metadata = { title: "Reservas | Rexi" };

const path = "/administradora/reservas";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, tiempoAgotado, errorAccion]} />}>
      <PageTitle
        title="Reservas"
        description="Si no respondes una pendiente antes de 24 horas del inicio, se cancela sola y le avisamos al residente."
        aside={<ButtonLink href="/administradora/zonas" variant="secondary">Zonas comunes</ButtonLink>}
      />
      <Reservas key={estado} estado={estado} />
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
