import { Suspense } from "react";
import { Plus } from "@phosphor-icons/react/ssr";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { USE_DEMO_DATA } from "@/lib/constants";
import { MisReservas } from "./MisReservas";
import { MisReservasApi } from "./MisReservasApi";

export const metadata = { title: "Mis reservas | Rexi" };

const path = "/residente/reservas";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell surface="residente" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, sinConexion, tiempoAgotado]} />}>
      <PageTitle
        title="Mis reservas"
        description="Zonas comunes de tu conjunto, sin costo."
        aside={
          estado === "sin-conexion" ? (
            <Button icon={Plus} disabled>
              Reservar
            </Button>
          ) : (
            <ButtonLink href="/residente/reservas/nueva" icon={Plus}>
              Reservar
            </ButtonLink>
          )
        }
      />
      {USE_DEMO_DATA ? <MisReservas key={estado} estado={estado} hecha={param(p, "hecha") === "1"} /> : <MisReservasApi hecha={param(p, "hecha") === "1"} />}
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
