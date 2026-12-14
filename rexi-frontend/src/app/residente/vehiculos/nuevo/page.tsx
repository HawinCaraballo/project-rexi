import { Suspense } from "react";
import { Shell } from "../../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../../_wireframes/States";
import { vehiculoPorId } from "../../../administradora/vehiculos/datos";
import { RegistrarVehiculo } from "./RegistrarVehiculo";

export const metadata = { title: "Registrar vehículo | Rexi" };

const path = "/residente/vehiculos/nuevo";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const id = param(p, "id");
  // Lo creado en la demo solo existe en el navegador: el formulario lo busca en el almacén.
  const actual = vehiculoPorId(id ?? "");
  const estado = param(p, "estado") ?? "normal";
  // Sin id se registra en la unidad del residente de la demo (A-103, ver hogar.ts).
  const unidad = actual?.unidadId ?? "A-103";
  return (
    <Shell
      surface="residente"
      current="/residente/vehiculos"
      back={`/residente/vehiculos?unidad=${unidad}`}
      states={
        <StateBar
          path={path}
          current={id ? "corregir" : estado}
          options={[
            { value: "normal", label: "Registrar" },
            { value: "sin-conexion", label: "Falla al subir la foto" },
            { value: "otro-formato", label: "Placa con otro formato" },
          ]}
          extra={{}}
        />
      }
    >
      <RegistrarVehiculo key={`${id}-${estado}`} unidad={unidad} id={id} estado={estado} />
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
