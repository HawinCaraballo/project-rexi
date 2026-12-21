import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { ProponerMulta } from "./ProponerMulta";

export const metadata = { title: "Multas | Rexi" };

const path = "/porteria/multas";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("multas");
  return (
    <Shell surface="porteria" current={path} states={<StateBar path={path} current={estado} options={baseStates} />}>
      <PageTitle title={t("gate.title")} description={t("gate.description")} />
      <ProponerMulta />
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
