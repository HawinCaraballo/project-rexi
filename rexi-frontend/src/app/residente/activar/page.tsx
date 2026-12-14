import { Suspense } from "react";
import { conjunto } from "@/data";
import { PageTitle, Shell } from "../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../_wireframes/States";
import { primerNombre, residentePorId } from "../../administradora/residentes/datos";
import { Activar } from "./Activar";

export const metadata = { title: "Activar mi cuenta | Rexi" };

const path = "/residente/activar";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const escenario = param(await searchParams, "enlace") ?? "normal";
  // La misma persona del Inicio de ejemplo (A-103), para seguir el recorrido completo.
  const residente = residentePorId("res-p-A-103")!;
  return (
    <Shell
      surface="acceso"
      current={path}
      states={
        <StateBar
          path={path}
          name="enlace"
          label="Enlace"
          current={escenario}
          options={[
            { value: "normal", label: "Vigente" },
            { value: "vencido", label: "Vencido" },
            { value: "usado", label: "Ya usado" },
            { value: "existe", label: "Correo con cuenta" },
            { value: "no-acepta", label: "No autoriza" },
            { value: "error", label: "Error al activar" },
          ]}
        />
      }
    >
      <PageTitle title={`Hola, ${primerNombre(residente.nombre)}`} description={`Activa tu cuenta de ${conjunto.nombre.replace("Conjunto Residencial ", "")} en un minuto.`} />
      <Activar key={escenario} residente={residente} escenario={escenario} />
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
