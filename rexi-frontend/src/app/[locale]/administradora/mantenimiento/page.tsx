import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { Mantenimiento } from "./Mantenimiento";

export const metadata = { title: "Mantenimiento | Rexi" };

const path = "/administradora/mantenimiento";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("mantenimiento");
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={baseStates} />}>
      <PageTitle title={t("title")} description={t("description")} />
      <Mantenimiento />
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
