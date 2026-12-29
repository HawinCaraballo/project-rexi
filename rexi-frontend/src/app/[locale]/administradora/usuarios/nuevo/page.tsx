import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { NuevoUsuario } from "./NuevoUsuario";

export const metadata = { title: "Nuevo usuario | Rexi" };

const path = "/administradora/usuarios/nuevo";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  const rol = param(p, "rol") === "guard" ? "guard" : "admin";
  return (
    <Shell
      surface="administradora"
      current="/administradora/usuarios"
      back="/administradora/usuarios"
      states={<StateBar path={path} current={estado} extra={{ rol }} options={[{ value: "normal", label: "Formulario" }, { value: "error", label: "Error al guardar" }, { value: "tiempo-agotado", label: "Tiempo agotado al crear" }]} />}
    >
      <NuevoUsuario key={`${estado}-${rol}`} estado={estado} rolInicial={rol} />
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
