import { Suspense } from "react";
import { Plus } from "@phosphor-icons/react/ssr";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { fechaCorta } from "@/lib/fechas";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { AHORA } from "@/data";
import { PLAZO_HABILES, SIGUIENTE_NUMERO, sumarHabiles } from "./datos";
import { MisPqrs } from "./MisPqrs";
import { USE_DEMO_DATA } from "@/lib/constants";
import { MisPqrsApi } from "./MisPqrsApi";

export const metadata = { title: "PQRS | Rexi" };

const path = "/residente/pqrs";

/** Lo que dejó la acción anterior. El texto vive aquí, no en la URL. */
const avisos: Record<string, string> = {
  radicada: `Radicada con el número ${SIGUIENTE_NUMERO}. La administración tiene hasta el ${fechaCorta(sumarHabiles(AHORA, PLAZO_HABILES))} para responder.`,
};

/** Con la API, el número y el plazo los da el servidor al radicar. */
function avisoApi(hecho?: string, numero?: string, vence?: string) {
  if (hecho !== "radicada" || !numero || !vence) return undefined;
  return `Radicada con el número ${numero}. La administración tiene hasta el ${fechaCorta(vence)} para responder.`;
}

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell surface="residente" current={path} back="/residente/mas" states={<StateBar path={path} current={estado} options={[...baseStates, sinConexion, tiempoAgotado]} />}>
      <PageTitle
        title="PQRS"
        description="Peticiones, quejas, reclamos y sugerencias. Solo las ven tú y la administración."
        aside={
          estado === "sin-conexion" ? (
            <Button icon={Plus} disabled>
              Nueva PQRS
            </Button>
          ) : (
            <ButtonLink href="/residente/pqrs/nueva" icon={Plus}>
              Nueva PQRS
            </ButtonLink>
          )
        }
      />
      {USE_DEMO_DATA ? (
        <MisPqrs key={estado} estado={estado} aviso={avisos[param(p, "hecho") ?? ""]} />
      ) : (
        <MisPqrsApi aviso={avisoApi(param(p, "hecho"), param(p, "numero"), param(p, "vence"))} />
      )}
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
