import { Suspense } from "react";
import { unidadPorId } from "@/data";
import { NoExiste } from "@/components/ui/Estados";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { UnidadForm } from "./UnidadForm";
import { UnidadApi } from "./UnidadApi";
import { USE_DEMO_DATA } from "@/lib/constants";

export const metadata = { title: "Unidad | Rexi" };

const path = "/administradora/estructura/unidad";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const estado = param(p, "estado") ?? "normal";
  if (!USE_DEMO_DATA)
    return (
      <Shell surface="administradora" current="/administradora/estructura" back="/administradora/estructura">
        <UnidadApi id={param(p, "unidad")} />
      </Shell>
    );
  // «Descuadre al guardar» se ve editando una unidad: si no viene ninguna, se usa A-102.
  const id = param(p, "unidad") ?? (estado === "descuadre" ? "A-102" : undefined);
  // E8: el enlace trae una unidad que no existe (o se eligió el escenario).
  const noExiste = estado === "no-existe" || Boolean(id && !unidadPorId(id));
  const unidad = id && !noExiste ? unidadPorId(id) : undefined;
  return (
    <Shell
      surface="administradora"
      current="/administradora/estructura"
      back="/administradora/estructura"
      states={
        <StateBar
          path={path}
          current={estado}
          extra={id ? { unidad: id } : {}}
          options={[
            { value: "normal", label: "Formulario" },
            { value: "error", label: "Error al guardar" },
            { value: "descuadre", label: "Descuadre al guardar" },
            { value: "cuota-fija", label: "Cuota fija" },
            { value: "no-existe", label: "Unidad inexistente" },
          ]}
        />
      }
    >
      {noExiste ? (
        <NoExiste titulo="Esta unidad ya no existe" descripcion="Puede que el enlace sea viejo." volver="/administradora/estructura" etiqueta="Volver a la estructura" />
      ) : (
        <>
          <PageTitle title={unidad ? `Editar unidad ${unidad.id}` : "Agregar unidad"} />
          <UnidadForm key={`${estado}-${id ?? "nueva"}`} unidad={unidad} estado={estado} />
        </>
      )}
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
