import { Suspense } from "react";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { USE_DEMO_DATA } from "@/lib/constants";
import { escenarioDe, escenarios, hogarDe } from "./hogar";
import { MiHogar } from "./MiHogar";
import { SelectorUnidad } from "./SelectorUnidad";

export const metadata = { title: "Mi hogar | Rexi" };

const path = "/residente/hogar";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  // «Arrendatario sin activar» solo existe con un arrendatario invitado.
  const escenario = estado === "sin-activar" ? "arrienda" : escenarioDe(param(p, "escenario"));
  const h = hogarDe(escenario);
  return (
    <Shell
      surface="residente"
      current={path}
      back="/residente/mas"
      states={
        <>
          <StateBar path={path} name="escenario" label="Escenario" current={escenario} options={escenarios} />
          <StateBar path={path} current={estado} extra={{ escenario }} options={[...baseStates.map((o) => (o.value === "vacio" ? { ...o, label: "Sin nadie" } : o)), { value: "sin-activar", label: "Arrendatario sin activar" }, sinConexion, tiempoAgotado]} />
        </>
      }
    >
      {USE_DEMO_DATA && <PageTitle title="Mi hogar" description={`Unidad ${h.unidad}`} aside={h.otras.length > 0 ? <SelectorUnidad actual={h.unidad} otras={h.otras} /> : undefined} />}
      <MiHogar key={`${escenario}-${estado}`} escenario={escenario} estado={estado} invitado={param(p, "invitado")} unidad={param(p, "unidad")} />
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
