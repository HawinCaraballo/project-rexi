import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, errorAccion, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { comunicadoPorId } from "../datos";
import { Detalle } from "./Detalle";

export const metadata = { title: "Comunicado | Rexi" };

const path = "/administradora/comunicados/detalle";

const escenarios = [
  { value: "com-1", label: "Publicado e importante" },
  { value: "com-3", label: "Editado, con adjunto" },
  { value: "com-2", label: "Programado" },
  { value: "com-5", label: "Retirado" },
];

import { USE_DEMO_DATA } from "@/lib/constants";
import { DetalleApi } from "./DetalleApi";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const c = comunicadoPorId(param(p, "id") ?? "") ?? comunicadoPorId("com-1")!;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/comunicados"
      back="/administradora/comunicados"
      states={
        <>
          <StateBar path={path} name="id" label="Escenario" current={c.id} options={escenarios} />
          <StateBar path={path} current={estado} extra={{ id: c.id }} options={[{ value: "normal", label: "Con datos" }, { value: "cargando", label: "Cargando" }, { value: "error", label: "Error" }, tiempoAgotado, errorAccion]} />
        </>
      }
    >
      {USE_DEMO_DATA ? <Detalle key={`${c.id}-${estado}`} comunicado={c} estado={estado} /> : <DetalleApi key={param(p, "id") ?? ""} id={param(p, "id") ?? ""} />}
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
