import { Suspense } from "react";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { rolDe, roles } from "../rol";
import { MisVisitantes } from "./MisVisitantes";

export const metadata = { title: "Mis visitantes | Rexi" };

const path = "/residente/visitantes";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  const rol = rolDe(param(p, "rol"));
  return (
    <Shell
      surface="residente"
      current={path}
      states={
        <>
          <StateBar path={path} name="rol" label="Rol" current={rol} options={roles} />
          <StateBar path={path} current={estado} extra={rol === "vive" ? {} : { rol }} options={[...baseStates, sinConexion, tiempoAgotado]} />
        </>
      }
    >
      <PageTitle title="Mis visitantes" />
      <MisVisitantes key={`${rol}-${estado}`} estado={estado} rol={rol} />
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
