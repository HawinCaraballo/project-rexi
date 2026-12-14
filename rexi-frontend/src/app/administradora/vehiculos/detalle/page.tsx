import { Suspense } from "react";
import { Shell } from "../../../_wireframes/Shell";
import { StateBar, errorAccion, param, tiempoAgotado, type SearchParams } from "../../../_wireframes/States";
import { vehiculoPorId, vehiculosAdmin } from "../datos";
import { Detalle } from "./Detalle";

export const metadata = { title: "Vehículo | Rexi" };

const path = "/administradora/vehiculos/detalle";

const porUnidad = (u: string) => vehiculosAdmin.find((v) => v.unidadId === u)!.id;

const escenarios = [
  { value: "veh-sup-1", label: "Sin alertas" },
  { value: "veh-extra-3", label: "Placa en otra unidad" },
  { value: "veh-sup-3", label: "Tarjeta a otro nombre" },
  { value: "veh-extra-1", label: "Más vehículos que parqueaderos" },
  { value: porUnidad("A-101"), label: "Aprobado" },
  { value: porUnidad("B-404"), label: "Rechazado" },
  { value: porUnidad("A-502"), label: "Dado de baja" },
  { value: "veh-sup-7", label: "Baja por fin de contrato" },
  { value: "veh-sup-4", label: "Sin parqueadero asignado" },
  { value: "veh-sup-5", label: "Reenviado tras corrección" },
  { value: "veh-sup-6", label: "Placa con otro formato" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const id = param(p, "id");
  // Lo registrado en la demo solo existe en el navegador: el detalle lo busca en el almacén por `id`.
  const vehiculo = vehiculoPorId(id ?? "") ?? vehiculoPorId("veh-sup-1")!;
  const pedido = id ?? vehiculo.id;
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/vehiculos"
      back="/administradora/vehiculos"
      states={
        <>
          <StateBar path={path} name="id" label="Escenario" current={pedido} options={escenarios} />
          <StateBar path={path} current={estado} extra={{ id: pedido }} options={[{ value: "normal", label: "Con datos" }, { value: "cargando", label: "Cargando" }, { value: "error", label: "Error" }, tiempoAgotado, errorAccion]} />
        </>
      }
    >
      <Detalle key={`${pedido}-${estado}`} id={pedido} vehiculo={vehiculo} estado={estado} />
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
