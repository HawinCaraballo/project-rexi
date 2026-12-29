import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { Bandeja } from "@/modules/notifications/components/Bandeja";

export const metadata = { title: "Notificaciones | Rexi" };

const path = "/residente/notificaciones";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("notificaciones");
  return (
    <Shell surface="residente" current={path} back="/residente/mas" states={<StateBar path={path} current={estado} options={baseStates} />}>
      <PageTitle title={t("title")} description={t("description")} />
      <Bandeja vacio={t("emptyDescription")} />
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
