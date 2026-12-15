import { Suspense } from "react";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { USE_DEMO_DATA } from "@/lib/constants";
import { InvitarArrendatario } from "./InvitarArrendatario";

export const metadata = { title: "Invitar arrendatario | Rexi" };

const path = "/residente/hogar/arrendatario";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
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
      {USE_DEMO_DATA && <PageTitle title="Invitar arrendatario" description="Unidad A-301" />}
      <InvitarArrendatario key={estado} estado={estado} unidad={param(p, "unidad")} />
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
