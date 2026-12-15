import { Suspense } from "react";
import { Buildings } from "@phosphor-icons/react/ssr";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, sinConexion, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { primerNombre } from "../../administradora/residentes/datos";
import { escenarioDe, escenarios, hogarDe } from "../hogar/hogar";
import { SelectorUnidad } from "../hogar/SelectorUnidad";
import { USE_DEMO_DATA } from "@/lib/constants";
import { Inicio } from "./Inicio";

export const metadata = { title: "Inicio | Rexi" };

const path = "/residente/inicio";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const escenario = escenarioDe(param(p, "escenario"));
  const estado = param(p, "estado") ?? "normal";
  const h = hogarDe(escenario);
  return (
    <Shell
      surface="residente"
      current={path}
      states={
        USE_DEMO_DATA && <>
          <StateBar path={path} name="escenario" label="Escenario" current={escenario} options={escenarios} />
          <StateBar
            path={path}
            current={estado}
            extra={{ escenario }}
            options={[
              { value: "normal", label: "Con datos" },
              { value: "completo", label: "Pasos completos" },
              { value: "aviso-bloqueo", label: "Aviso antes del bloqueo" },
              { value: "mora", label: "En mora" },
              { value: "cargando", label: "Cargando" },
              { value: "error", label: "Error" },
              sinConexion,
              tiempoAgotado,
            ]}
          />
        </>
      }
    >
      {USE_DEMO_DATA && <PageTitle title={`Hola, ${primerNombre(h.yo.nombre)}`} description={
          <span className="inline-flex items-center gap-2">
            <Buildings size={20} aria-hidden />
            Unidad {h.unidad}
          </span>
        } aside={h.otras.length > 0 ? <SelectorUnidad actual={h.unidad} otras={h.otras} /> : undefined} />}
      <Inicio key={`${escenario}-${estado}`} escenario={escenario} estado={estado} nuevo={param(p, "nuevo") === "1"} unidad={param(p, "unidad")} />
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
