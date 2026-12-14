import { Suspense } from "react";
import { Shell } from "../../../_wireframes/Shell";
import { StateBar, baseStates, errorAccion, param, tiempoAgotado, type SearchParams } from "../../../_wireframes/States";
import { EstadoDeCuenta } from "./EstadoDeCuenta";

export const metadata = { title: "Estado de cuenta | Rexi" };

const path = "/administradora/cuotas/estado-de-cuenta";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const sp = await searchParams;
  const estado = param(sp, "estado") ?? "normal";
  // La ficha del residente enlaza aquí con ?unidad=.
  const unidad = param(sp, "unidad");
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={[...baseStates, tiempoAgotado, errorAccion, { value: "anular-mora", label: "Anulación que devuelve la mora" }]} />}>
      <EstadoDeCuenta key={`${estado}-${unidad ?? ""}`} estado={estado} unidadInicial={unidad} />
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
