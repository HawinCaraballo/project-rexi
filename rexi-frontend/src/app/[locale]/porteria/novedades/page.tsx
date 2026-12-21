import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { Reportar } from "./Reportar";

export const metadata = { title: "Novedades | Rexi" };

const path = "/porteria/novedades";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("novedades");
  return (
    <Shell surface="porteria" current={path} states={<StateBar path={path} current={estado} options={baseStates} />}>
      <PageTitle title={t("gate.title")} description={t("gate.description")} />
      <Reportar />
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
