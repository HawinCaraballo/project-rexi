import { Suspense } from "react";
import { Shell } from "../../_wireframes/Shell";
import { StateBar, baseStates, param, tiempoAgotado, type SearchParams } from "../../_wireframes/States";
import { Directorio } from "./Directorio";

export const metadata = { title: "Residentes | Rexi" };

const path = "/administradora/residentes";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates.map((o) => (o.value === "vacio" ? { ...o, label: "Sin residentes" } : o)), tiempoAgotado]} />}>
      <Directorio key={estado} estado={estado} enviada={param(p, "enviada")} cambio={param(p, "cambio")} sinCorreo={param(p, "sin-correo") === "1"} />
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
