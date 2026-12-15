import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { USE_DEMO_DATA } from "@/lib/constants";
import { PanelInicio } from "../direccion/[v]/administradora/Panel";
import { InicioAdminApi } from "./InicioApi";

export const metadata = { title: "Inicio | Rexi" };

const path = "/administradora";

const opciones = [
  { value: "normal", label: "Con datos" },
  { value: "cargando", label: "Cargando" },
  { value: "nuevo", label: "Conjunto nuevo" },
  { value: "error", label: "Error" },
  { value: "nada", label: "Nada por atender" },
  { value: "estructura", label: "Estructura incompleta" },
  tiempoAgotado,
];

/** Panel de inicio de la administradora (aprobado por el CEO, 2026-12-11). */
async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={opciones} />}>
      {USE_DEMO_DATA ? <PanelInicio variante="b" real estado={estado} /> : <InicioAdminApi />}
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
