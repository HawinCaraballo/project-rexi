import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { pqrsPorId, type Pqrs } from "../../../residente/pqrs/datos";
import { Detalle } from "./Detalle";
import { USE_DEMO_DATA } from "@/lib/constants";
import { DetalleApi } from "./DetalleApi";

export const metadata = { title: "PQRS | Rexi" };

const path = "/administradora/pqrs/detalle";

/** Supuesto: la PQRS-2026-038 después de que el residente confirmó la respuesta. */
const base38 = pqrsPorId("pqrs-38")!;
const cerradaPorResidente: Pqrs = {
  ...base38,
  id: "pqrs-38-cerrada",
  estado: "cerrada",
  historial: [...base38.historial, { fecha: "2026-12-09T19:10:00-05:00", tipo: "cerrada", por: base38.autor }],
};
const buscar = (id: string) => (id === cerradaPorResidente.id ? cerradaPorResidente : pqrsPorId(id));

const escenarios = [
  { value: "pqrs-40", label: "Recibida a tiempo" },
  { value: "pqrs-28", label: "Vencida" },
  { value: "pqrs-33", label: "En trámite, por vencer" },
  { value: "pqrs-35", label: "Queja sobre otro residente" },
  { value: "pqrs-30", label: "Reabierta" },
  { value: "pqrs-38", label: "Respondida" },
  { value: "pqrs-39", label: "Enlazada a otra" },
  { value: "pqrs-38-cerrada", label: "Cerrada por el residente" },
  { value: "pqrs-22", label: "Cerrada sola" },
  { value: "pqrs-25", label: "Cerrada por fin de contrato" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const pqrs = buscar(param(p, "id") ?? "") ?? pqrsPorId("pqrs-28")!;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/pqrs"
      back="/administradora/pqrs"
      states={
        <>
          <StateBar path={path} name="id" label="Escenario" current={pqrs.id} options={escenarios} />
          <StateBar path={path} current={estado} extra={{ id: pqrs.id }} options={[{ value: "normal", label: "Con datos" }, { value: "cargando", label: "Cargando" }, { value: "error", label: "Error" }, { value: "error-envio", label: "Error al enviar" }, { ...tiempoAgotado, label: "Tiempo agotado al responder" }]} />
        </>
      }
    >
      {USE_DEMO_DATA ? <Detalle key={`${pqrs.id}-${estado}`} pqrs={pqrs} estado={estado} /> : <DetalleApi id={param(p, "id") ?? ""} />}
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
