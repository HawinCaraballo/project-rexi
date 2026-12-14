import { Suspense } from "react";
import { Plus } from "@phosphor-icons/react/ssr";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { PageTitle, Shell } from "../../_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "../../_wireframes/States";
import { Encomiendas } from "./Encomiendas";

export const metadata = { title: "Encomiendas | Rexi" };

const path = "/porteria/encomiendas";

/** Aviso al volver de registrar: el texto vive aquí, no en la URL. */
const avisos: Record<string, string> = {
  unidad: "Llegada registrada. Le avisamos al residente con su código de retiro.",
  "sin-unidad": "Llegada registrada sin unidad. Queda en «Sin unidad» hasta que la asignes.",
  cola: "Llegada guardada en este equipo. Se envía y se avisa al residente cuando vuelva la conexión.",
};

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell surface="porteria" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, { value: "codigo-bloqueado", label: "Código bloqueado" }, sinConexion, tiempoAgotado]} />}>
      <PageTitle
        title="Encomiendas"
        description="Las de todos los turnos. Se entregan con el código de retiro del residente."
        aside={<ButtonLink href="/porteria/encomiendas/nueva" icon={Plus}>Registrar llegada</ButtonLink>}
      />
      <Encomiendas key={estado} estado={estado} registrada={avisos[param(p, "registrada") ?? ""]} />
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
