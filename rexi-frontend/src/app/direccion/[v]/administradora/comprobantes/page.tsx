import { Suspense } from "react";
import { notFound } from "next/navigation";
import { PageTitle } from "../../../../_wireframes/Shell";
import { Comprobantes } from "../../../../administradora/cuotas/comprobantes/Comprobantes";
import { MarcoAdministradora } from "../../../_marco/Marcos";
import { esVariante } from "../../../_marco/variantes";

export const metadata = { title: "Comprobantes por validar | Rexi" };

export function generateStaticParams() {
  return [{ v: "a" }, { v: "b" }];
}

async function Contenido({ params }: { params: Promise<{ v: string }> }) {
  const { v } = await params;
  if (!esVariante(v)) notFound();
  return (
    <MarcoAdministradora variante={v} actual={`/direccion/${v}/administradora/comprobantes`} ruta="/administradora/comprobantes">
      <PageTitle title="Comprobantes por validar" description="Compara cada comprobante con lo recibido en la cuenta del conjunto. Mientras está por validar, los bloqueos por mora de esa unidad quedan suspendidos." />
      <Comprobantes estado="normal" />
    </MarcoAdministradora>
  );
}

export default function Page(props: { params: Promise<{ v: string }> }) {
  return (
    <Suspense>
      <Contenido {...props} />
    </Suspense>
  );
}
