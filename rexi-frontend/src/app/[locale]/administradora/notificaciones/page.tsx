import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { Bandeja } from "@/modules/notifications/components/Bandeja";

export const metadata = { title: "Notificaciones | Rexi" };

const path = "/administradora/notificaciones";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("notificaciones");
  return (
    <Shell surface="administradora" current={path} back="/" states={<StateBar path={path} current={estado} options={baseStates} />}>
      <PageTitle title={t("title")} description={t("descriptionAdmin")} />
      <Bandeja vacio={t("emptyDescriptionAdmin")} />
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
