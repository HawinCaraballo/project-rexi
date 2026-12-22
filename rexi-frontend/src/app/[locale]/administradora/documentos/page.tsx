import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { Documentos } from "./Documentos";

export const metadata = { title: "Documentos | Rexi" };

const path = "/administradora/documentos";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("documentos");
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={baseStates} />}>
      <PageTitle title={t("admin.title")} description={t("admin.description")} />
      <Documentos />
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
