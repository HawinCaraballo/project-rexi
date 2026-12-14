import { Suspense } from "react";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Skeleton } from "@/components/ui/DataTable";
import { NoExiste } from "@/components/ui/Estados";
import { PageTitle, Shell } from "../../../_wireframes/Shell";
import { StateBar, errorAccion, param, type SearchParams } from "../../../_wireframes/States";
import { misVisitas } from "../visitas";
import { DetalleVisita } from "./DetalleVisita";

export const metadata = { title: "QR de la visita | Rexi" };

export function generateStaticParams() {
  return misVisitas.map((v) => ({ id: v.id }));
}

async function Contenido({ params, searchParams }: { params: Promise<{ id: string }>; searchParams: SearchParams }) {
  const { id } = await params;
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  const nuevo = param(p, "nuevo") === "1";
  const path = `/residente/visitantes/${id}`;
  return (
    <Shell
      surface="residente"
      current="/residente/visitantes"
      back="/residente/visitantes"
      states={
        <StateBar
          path={path}
          current={estado}
          options={[
            { value: "normal", label: "Con datos" },
            { value: "cargando", label: "Cargando" },
            { value: "error", label: "Error" },
            { ...errorAccion, label: "Error al cancelar o extender" },
            { value: "no-existe", label: "No existe" },
          ]}
        />
      }
    >
      <DetalleVisita
        id={id}
        estado={estado}
        nuevo={nuevo}
        titulo={<PageTitle title="QR de la visita" />}
        noExiste={<NoExiste titulo="Esta visita ya no existe" descripcion="El enlace es viejo o la visita se borró." volver="/residente/visitantes" etiqueta="Volver a mis visitantes" />}
        otro={
          estado === "error" ? (
            <Banner tone="error" action={<ButtonLink href={path} size="sm" variant="secondary">Reintentar</ButtonLink>}>
              No pudimos cargar la visita. Revisa tu conexión e intenta de nuevo.
            </Banner>
          ) : estado === "cargando" ? (
            <div aria-busy="true" className="flex flex-col items-center gap-4 rounded-lg bg-surface shadow-card p-card">
              <span className="sr-only">Cargando la visita</span>
              <Skeleton className="size-56" />
              <Skeleton className="h-6 w-32" />
            </div>
          ) : undefined
        }
      />
    </Shell>
  );
}

export default function Page(props: { params: Promise<{ id: string }>; searchParams: SearchParams }) {
  return (
    <Suspense>
      <Contenido {...props} />
    </Suspense>
  );
}
