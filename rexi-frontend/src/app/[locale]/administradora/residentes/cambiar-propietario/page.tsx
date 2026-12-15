import { Suspense } from "react";
import { unidadPorId } from "@/data";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { USE_DEMO_DATA } from "@/lib/constants";
import { CambiarPropietario } from "./CambiarPropietario";

export const metadata = { title: "Cambiar propietario | Rexi" };

const path = "/administradora/residentes/cambiar-propietario";

const escenarios = [
  { value: "A-303", label: "Con saldo pendiente" },
  { value: "A-301", label: "Con arrendatario" },
  { value: "A-204", label: "Al día" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  // Con la API, `unidad` es el id de la unidad; en la demo, su etiqueta («A-303»).
  const unidad = !USE_DEMO_DATA ? (param(p, "unidad") ?? "") : unidadPorId(param(p, "unidad") ?? "") ? param(p, "unidad")! : "A-303";
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell
      surface="administradora"
      current="/administradora/residentes"
      back={`/administradora/residentes/ficha?id=res-p-${unidad}`}
      states={
        <>
          <StateBar path={path} name="unidad" label="Escenario" current={unidad} options={escenarios} />
          <StateBar path={path} current={estado} extra={{ unidad }} options={[
                { value: "normal", label: "Formulario" },
                { value: "cargando", label: "Cargando" },
                { value: "sin-correo", label: "Comprador sin correo" },
                { value: "error", label: "Error al guardar" },
                { value: "tiempo-agotado", label: "Tiempo agotado al confirmar" },
              ]} />
        </>
      }
    >
      {USE_DEMO_DATA && <PageTitle title={`Cambiar propietario de ${unidad}`} description="Cuando se vende la unidad. El propietario actual pierde el acceso; la deuda y el historial quedan en la unidad." />}
      <CambiarPropietario key={`${unidad}-${estado}`} unidad={unidad} estado={estado} />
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
