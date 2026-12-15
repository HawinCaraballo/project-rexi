import { Suspense } from "react";
import { conjunto } from "@/data";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, sinConexion, type SearchParams } from "@/app/_wireframes/States";
import { Ingresar } from "./Ingresar";

export const metadata = { title: "Ingresar | Rexi" };

const path = "/residente/ingresar";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  const escenario = param(params, "estado") ?? "normal";
  // Enlace del correo de recuperación: ?estado=nueva&correo=…&token=…
  const correo = param(params, "correo");
  const token = param(params, "token");
  return (
    <Shell
      surface="acceso"
      current={path}
      states={
        <StateBar
          path={path}
          current={escenario}
          options={[
            { value: "normal", label: "Ingresar" },
            { value: "error", label: "No coinciden" },
            { value: "recuperar", label: "Recuperar contraseña" },
            { value: "nueva", label: "Crear contraseña nueva" },
            { value: "enlace-vencido", label: "Enlace de recuperación vencido" },
            sinConexion,
          ]}
        />
      }
    >
      <PageTitle title={escenario === "nueva" ? "Contraseña nueva" : "Ingresar"} description={conjunto.nombre} />
      <Ingresar key={escenario} escenario={escenario} correo={correo} token={token} />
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
