import { Suspense } from "react";
import { Plus } from "@phosphor-icons/react/ssr";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { PageTitle, Shell } from "../../_wireframes/Shell";
import { StateBar, baseStates, param, tiempoAgotado, type SearchParams } from "../../_wireframes/States";
import { Comunicados } from "./Comunicados";
import type { EstadoComunicado } from "./datos";

export const metadata = { title: "Comunicados | Rexi" };

const path = "/administradora/comunicados";

/** Lo que dejó la acción anterior. El texto vive aquí, no en la URL. */
const avisos: Record<string, { texto: string; vista: EstadoComunicado }> = {
  publicado: { texto: "Publicado. Les llega una notificación a los residentes con cuenta activa.", vista: "publicado" },
  programado: { texto: "Programado. Lo puedes editar o cancelar hasta la hora de publicación.", vista: "programado" },
  "programado-editado": { texto: "Cambios guardados. Se publica a la hora programada.", vista: "programado" },
  editado: { texto: "Cambios guardados. Los residentes lo ven con la marca «Editado».", vista: "publicado" },
  retirado: { texto: "Retirado. Los residentes ya no lo ven y queda en «Retirados».", vista: "retirado" },
  cancelado: { texto: "Programación cancelada. No se publicará.", vista: "programado" },
};

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  const aviso = avisos[param(p, "hecho") ?? ""];
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, tiempoAgotado]} />}>
      <PageTitle title="Comunicados" description="Sin comentarios. Si un residente necesita responder, lo hace por PQRS." aside={<ButtonLink href="/administradora/comunicados/nuevo" icon={Plus}>Nuevo comunicado</ButtonLink>} />
      <Comunicados key={estado} estado={estado} aviso={aviso?.texto} vistaInicial={aviso?.vista} />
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
