import { Suspense } from "react";
import { conjunto } from "@/data";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { primerNombre, residentePorId } from "../../administradora/residentes/datos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { Activar } from "./Activar";

export const metadata = { title: "Activar mi cuenta | Rexi" };

const path = "/residente/activar";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const escenario = param(p, "enlace") ?? "normal";
  // Con la API, el enlace del correo trae el token: /residente/activar?t=…
  const token = param(p, "t");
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
      {USE_DEMO_DATA && <PageTitle title={`Hola, ${primerNombre(residente.nombre)}`} description={`Activa tu cuenta de ${conjunto.nombre.replace("Conjunto Residencial ", "")} en un minuto.`} />}
      <Activar key={escenario} residente={residente} escenario={escenario} token={token} />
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
