import { Suspense } from "react";
import { notFound } from "next/navigation";
import { MarcoResidente } from "../../_marco/Marcos";
import { esVariante } from "../../_marco/variantes";
import { InicioResidente } from "./InicioResidente";

export const metadata = { title: "Inicio | Rexi" };

export function generateStaticParams() {
  return [{ v: "a" }, { v: "b" }];
}

async function Contenido({ params }: { params: Promise<{ v: string }> }) {
  const { v } = await params;
  if (!esVariante(v)) notFound();
  return (
    <MarcoResidente variante={v} actual={`/direccion/${v}/residente`} ruta="/residente">
      <InicioResidente variante={v} />
    </MarcoResidente>
  );
}

export default function Page(props: { params: Promise<{ v: string }> }) {
  return (
    <Suspense>
      <Contenido {...props} />
    </Suspense>
  );
}
