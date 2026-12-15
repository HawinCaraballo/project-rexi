import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, errorAccion, param, type SearchParams } from "@/app/_wireframes/States";
import { pqrsPorId } from "../datos";
import { Detalle } from "./Detalle";
import { USE_DEMO_DATA } from "@/lib/constants";
import { DetalleApi } from "./DetalleApi";

export const metadata = { title: "PQRS | Rexi" };

const path = "/residente/pqrs/detalle";

const escenarios = [
  { value: "pqrs-36", label: "Respondida" },
  { value: "pqrs-41", label: "Recibida" },
  { value: "pqrs-30", label: "Reabierta, en trámite" },
  { value: "pqrs-22", label: "Cerrada" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const q = await searchParams;
  // Desarrollo: la consulta se limita a la unidad del residente, con id opaco y 404 neutro.
  const p = pqrsPorId(param(q, "id") ?? "") ?? pqrsPorId("pqrs-36")!;
  const estado = param(q, "estado") ?? "normal";
  return (
    <Shell surface="residente" current="/residente/pqrs" back="/residente/pqrs" states={
        <>
          <StateBar path={path} name="id" label="Escenario" current={p.id} options={escenarios} />
          <StateBar path={path} current={estado} extra={{ id: p.id }} options={[{ value: "normal", label: "Con datos" }, { value: "cargando", label: "Cargando" }, { value: "error", label: "Error" }, { ...errorAccion, label: "Error al confirmar o reabrir" }]} />
        </>
      }>
      {USE_DEMO_DATA ? <Detalle key={`${p.id}-${estado}`} pqrs={p} estado={estado} /> : <DetalleApi id={param(q, "id") ?? ""} />}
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
