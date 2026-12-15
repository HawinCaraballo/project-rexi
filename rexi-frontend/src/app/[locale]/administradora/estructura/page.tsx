import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { Estructura } from "./Estructura";

export const metadata = { title: "Estructura | Rexi" };

const path = "/administradora/estructura";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current={path}
      states={<StateBar path={path} current={estado} options={[...baseStates.map((o) => (o.value === "vacio" ? { ...o, label: "Conjunto nuevo" } : o)), { value: "descuadre", label: "Coeficientes no suman 100 %" }, { value: "cuota-fija", label: "Cuota fija" }, { value: "pendientes", label: "Filas pendientes" }, { value: "sin-presupuesto", label: "Presupuesto sin definir" }, tiempoAgotado]} />}
    >
      <Estructura key={estado} estado={estado} nuevo={param(p, "nuevo") === "1"} guardada={param(p, "guardada")} conjunto={param(p, "conjunto")} />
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
