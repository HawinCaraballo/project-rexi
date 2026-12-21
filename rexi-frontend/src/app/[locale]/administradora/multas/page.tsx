import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, errorAccion, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { Multas } from "./Multas";

export const metadata = { title: "Multas | Rexi" };

const path = "/administradora/multas";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("multas");
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, tiempoAgotado, errorAccion]} />}>
      <PageTitle title={t("title")} description={t("description")} />
      <Multas />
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
