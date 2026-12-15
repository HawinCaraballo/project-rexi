import { Suspense } from "react";
import { conjunto } from "@/data";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import type { Escenario } from "../importacion";
import { Importar } from "./Importar";
import { ImportarApi } from "./ImportarApi";
import { USE_DEMO_DATA } from "@/lib/constants";

export const metadata = { title: "Importar estructura | Rexi" };

const path = "/administradora/estructura/importar";
const escenarios: { value: Escenario; label: string }[] = [
  { value: "con-errores", label: "Filas con error" },
  { value: "sin-errores", label: "Sin errores" },
  { value: "descuadre", label: "Coeficientes no suman 100 %" },
  { value: "reimportacion", label: "Volver a importar" },
  { value: "ilegible", label: "Archivo ilegible" },
  { value: "retomar", label: "Vista previa sin confirmar" },
  { value: "cuota-fija", label: "Cuota fija" },
  { value: "archivo-grande", label: "Archivo grande" },
  { value: "conexion", label: "Conexión caída" },
  { value: "error-accion", label: "Error al confirmar" },
  { value: "sin-respuesta", label: "Sin respuesta al confirmar" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  if (!USE_DEMO_DATA)
    return (
      <Shell surface="administradora" current="/administradora/estructura" back="/administradora/estructura">
        <PageTitle title="Importar estructura" description="Cargas las torres y unidades del conjunto desde Excel." />
        <ImportarApi />
      </Shell>
    );
  const pedido = param(await searchParams, "archivo");
  const escenario = escenarios.find((e) => e.value === pedido)?.value ?? "con-errores";
  return (
    <Shell
      surface="administradora"
      current="/administradora/estructura"
      back="/administradora/estructura"
      states={<StateBar path={path} name="archivo" label="Archivo" current={escenario} options={escenarios} />}
    >
      <PageTitle title="Importar estructura" description={`Cargas las torres y unidades de ${conjunto.nombre.replace("Conjunto Residencial ", "")} desde Excel.`} />
      <Importar key={escenario} escenario={escenario} />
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
