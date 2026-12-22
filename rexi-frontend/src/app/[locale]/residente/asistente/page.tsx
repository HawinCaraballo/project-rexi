import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { Asistente } from "./Asistente";

export const metadata = { title: "Pregunta por el reglamento | Rexi" };

const path = "/residente/asistente";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("asistente");
  return (
    <Shell surface="residente" current={path} back="/residente/documentos" states={<StateBar path={path} current={estado} options={baseStates} />}>
      <PageTitle title={t("title")} description={t("description")} />
      <Asistente />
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
