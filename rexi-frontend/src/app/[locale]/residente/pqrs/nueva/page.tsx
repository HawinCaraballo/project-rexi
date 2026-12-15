import { Suspense } from "react";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { pqrsPorId } from "../datos";
import { SinAccesoRol, rolDe, roles, viveAhi } from "../../rol";
import { NuevaPqrs } from "./NuevaPqrs";
import { USE_DEMO_DATA } from "@/lib/constants";
import { NuevaPqrsApi } from "./NuevaPqrsApi";

export const metadata = { title: "Nueva PQRS | Rexi" };

const path = "/residente/pqrs/nueva";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  const anterior = pqrsPorId(param(p, "enlazada") ?? "");
  const rol = rolDe(param(p, "rol"));
  return (
    <Shell
      surface="residente"
      current="/residente/pqrs"
      back="/residente/pqrs"
      states={
        <>
          <StateBar path={path} name="rol" label="Rol" current={rol} options={roles} />
          <StateBar path={path} current={estado} extra={{ ...(anterior ? { enlazada: anterior.id } : {}), ...(rol === "vive" ? {} : { rol }) }} options={[{ value: "normal", label: "Nueva" }, { value: "error", label: "Error al radicar" }]} />
        </>
      }
    >
      <PageTitle title="Nueva PQRS" />
      {/* E6: las PQRS son de quien vive en la unidad (F6). */}
      {!USE_DEMO_DATA ? (
        <NuevaPqrsApi enlazada={param(p, "enlazada")} />
      ) : viveAhi(rol) ? (
        <NuevaPqrs key={estado} estado={estado} anterior={anterior} />
      ) : (
        <SinAccesoRol titulo="Solo quien vive en la unidad crea PQRS" />
      )}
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
