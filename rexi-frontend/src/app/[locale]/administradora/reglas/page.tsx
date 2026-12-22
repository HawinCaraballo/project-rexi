import { Suspense } from "react";
import { ClockCounterClockwise, Percent } from "@phosphor-icons/react/ssr";
import { getTranslations } from "next-intl/server";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, errorAccion, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { Reglas } from "./Reglas";
import { USE_DEMO_DATA } from "@/lib/constants";
import { ReglasApi } from "./ReglasApi";

export const metadata = { title: "Reglas del conjunto | Rexi" };

const path = "/administradora/reglas";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  const t = await getTranslations("interesMora");
  return (
    <Shell
      surface="administradora"
      current={path}
      states={<StateBar path={path} current={estado} options={[{ value: "normal", label: "Con datos" }, { value: "cargando", label: "Cargando" }, { value: "error", label: "Error" }, tiempoAgotado, errorAccion]} />}
    >
      <PageTitle
        title="Reglas del conjunto"
        description="Las reglas con riesgo legal vienen apagadas. Cada cambio queda en el historial."
        aside={
          <ButtonGroup align="end">
            <ButtonLink href="/administradora/reglas/interes-de-mora" variant="secondary" icon={Percent} block>
              {t("title")}
            </ButtonLink>
            <ButtonLink href="/administradora/reglas/historial" variant="secondary" icon={ClockCounterClockwise} block>
              Historial
            </ButtonLink>
          </ButtonGroup>
        }
      />
      {USE_DEMO_DATA ? <Reglas key={estado} estado={estado} /> : <ReglasApi />}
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
