import { Suspense } from "react";
import { notFound } from "next/navigation";
import { MarcoAdministradora } from "../../_marco/Marcos";
import { esVariante } from "../../_marco/variantes";
import { PanelInicio } from "./Panel";

export const metadata = { title: "Inicio | Rexi" };

export function generateStaticParams() {
  return [{ v: "a" }, { v: "b" }];
}

async function Contenido({ params }: { params: Promise<{ v: string }> }) {
  const { v } = await params;
  if (!esVariante(v)) notFound();
  return (
    <MarcoAdministradora variante={v} actual={`/direccion/${v}/administradora`} ruta="/administradora">
      <PanelInicio variante={v} />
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
