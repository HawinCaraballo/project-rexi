import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../../_wireframes/States";
import { zonaPorId, zonas, type Zona } from "../../../residente/reservas/datos";
import { EditarZona } from "./EditarZona";

export const metadata = { title: "Editar zona | Rexi" };

const path = "/administradora/zonas/editar";

/** Valores de partida de una zona nueva (Supuesto: se ajustan al crearla). */
const ZONA_NUEVA: Zona = { id: "nueva", nombre: "", abre: 8, cierra: 20, bloque: 2, capacidad: 0, antelacion: 1, cancelarHasta: 24, maximoMes: 2, requiereAprobacion: false, cerradoDias: [] };

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  const id = param(p, "id") ?? "";
  const nueva = id === "nueva";
  const zona = nueva ? ZONA_NUEVA : (zonaPorId(id) ?? zonas[0]);
  return (
    <Shell
      surface="administradora"
      current="/administradora/reservas"
      back="/administradora/zonas"
      states={<StateBar path={path} current={estado} extra={{ id: zona.id }} options={[{ value: "normal", label: "Con datos" }, { value: "cargando", label: "Cargando" }, { value: "error", label: "Error al guardar" }]} />}
    >
      <PageTitle title={nueva ? "Agregar zona" : `Editar ${zona.nombre.toLowerCase()}`} />
      <EditarZona key={`${zona.id}-${estado}`} zona={zona} nueva={nueva} estado={estado} />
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
