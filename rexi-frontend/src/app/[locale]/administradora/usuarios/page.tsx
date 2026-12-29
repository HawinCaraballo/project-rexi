import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, type SearchParams } from "@/app/_wireframes/States";
import { ListaUsuarios } from "@/modules/staff/components/ListaUsuarios";
import { EncabezadoUsuarios } from "./Encabezado";

export const metadata = { title: "Usuarios | Rexi" };

const path = "/administradora/usuarios";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    // Sin estado vacío: siempre está al menos quien mira la lista.
    <Shell surface="administradora" current={path} states={<StateBar path={path} current={estado} options={baseStates.filter((e) => e.value !== "vacio")} />}>
      <EncabezadoUsuarios />
      <ListaUsuarios key={estado} estado={estado} />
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
