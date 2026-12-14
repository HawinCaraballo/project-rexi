import { Suspense } from "react";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, param, type SearchParams } from "../../../_wireframes/States";
import { InvitarArrendatario } from "./InvitarArrendatario";

export const metadata = { title: "Invitar arrendatario | Rexi" };

const path = "/residente/hogar/arrendatario";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const estado = param(await searchParams, "estado") ?? "normal";
  return (
    <Shell
      surface="residente"
      current="/residente/hogar"
      back="/residente/hogar?escenario=arrienda"
      states={
        <StateBar
          path={path}
          current={estado}
          options={[
            { value: "normal", label: "Formulario" },
            { value: "error", label: "Error al enviar" },
            { value: "vigente", label: "Ya hay arrendatario" },
            { value: "arrendatario", label: "Lo abre un arrendatario" },
          ]}
        />
      }
    >
      <PageTitle title="Invitar arrendatario" description="Unidad A-301" />
      <InvitarArrendatario key={estado} estado={estado} />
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
