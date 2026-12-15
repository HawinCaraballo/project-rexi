import { Suspense } from "react";
import { Shell } from "@/app/_wireframes/Shell";
import { StateBar, errorAccion, param, tiempoAgotado, type SearchParams } from "@/app/_wireframes/States";
import { residentePorId } from "../datos";
import { Ficha } from "./Ficha";

export const metadata = { title: "Ficha del residente | Rexi" };

const path = "/administradora/residentes/ficha";

const escenarios = [
  { value: "res-p-A-101", label: "Activo" },
  { value: "res-p-A-404", label: "Invitado" },
  { value: "res-p-B-503", label: "Enlace vencido" },
  { value: "res-p-A-503", label: "Sin cuenta" },
  { value: "res-p-B-204", label: "No aceptó la autorización" },
  { value: "res-a-A-301", label: "Contrato por vencer" },
  { value: "res-a-B-103", label: "En días de gracia" },
  { value: "res-a-A-504", label: "Retirado" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const pedido = param(p, "id");
  const residente = residentePorId(pedido ?? "") ?? residentePorId("res-p-B-503")!;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/residentes"
      back="/administradora/residentes"
      states={
        <>
          <StateBar path={path} name="id" label="Escenario" current={residente.id} options={escenarios} />
          <StateBar path={path} current={estado} extra={{ id: residente.id }} options={[{ value: "normal", label: "Con datos" }, { value: "cargando", label: "Cargando" }, { value: "error", label: "Error" }, tiempoAgotado, errorAccion]} />
        </>
      }
    >
      <Ficha key={`${pedido ?? residente.id}-${estado}`} id={pedido ?? residente.id} residente={residente} estado={estado} creado={param(p, "creado") === "1"} agregada={param(p, "agregada")} />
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
