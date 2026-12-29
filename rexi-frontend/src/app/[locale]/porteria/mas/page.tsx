import { getTranslations } from "next-intl/server";
import { ListaDestinos } from "@/app/_wireframes/ListaDestinos";
import { PageTitle, Shell, masPorteria } from "@/app/_wireframes/Shell";

export const metadata = { title: "Más | Rexi" };

/** «Más» de portería en celular: los destinos que no caben en la barra de abajo. */
export default async function Page() {
  const t = await getTranslations("nav");
  return (
    <Shell surface="porteria" current="/porteria/mas">
      <PageTitle title={t("more")} />
      <ListaDestinos destinos={masPorteria.map((d) => ({ ...d, label: t(d.label) }))} />
    </Shell>
  );
}
