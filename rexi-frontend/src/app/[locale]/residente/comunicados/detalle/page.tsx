import { Suspense } from "react";
import { FilePdf } from "@phosphor-icons/react/ssr";
import { residentePrincipal } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Skeleton } from "@/components/ui/DataTable";
import { NoExiste } from "@/components/ui/Estados";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { comunicadoPorId, comunicadosPara } from "../../../administradora/comunicados/datos";
import { MI_UNIDAD } from "../../reservas/datos";
import { PageTitle, Panel, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";

export const metadata = { title: "Comunicado | Rexi" };

const path = "/residente/comunicados/detalle";

const escenarios = [
  { value: "com-1", label: "Importante" },
  { value: "com-3", label: "Editado, con adjunto" },
  { value: "com-5", label: "Retirado" },
  { value: "com-99", label: "No existe" },
];

import { USE_DEMO_DATA } from "@/lib/constants";
import { DetalleApi } from "./DetalleApi";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const id = param(p, "id");
  // E8: un id que no existe (enlace viejo o mal copiado) no cae en otro comunicado.
  const existe = !id || Boolean(comunicadoPorId(id));
  const c = comunicadoPorId(id ?? "") ?? comunicadoPorId("com-1")!;
  const estado = param(p, "estado") ?? "normal";
  // Solo lo publicado para su audiencia. Un enlace viejo a uno retirado no muestra el contenido.
  const disponible = comunicadosPara(residentePrincipal(MI_UNIDAD).id).some((x) => x.id === c.id);
  return (
    <Shell
      surface="residente"
      current="/residente/comunicados"
      back="/residente/comunicados"
      states={
        <>
          <StateBar path={path} name="id" label="Escenario" current={existe ? c.id : "com-99"} options={escenarios} />
          <StateBar path={path} current={estado} extra={{ id: existe ? c.id : id! }} options={[{ value: "normal", label: "Con datos" }, { value: "cargando", label: "Cargando" }, { value: "error", label: "Error" }]} />
        </>
      }
    >
      {!USE_DEMO_DATA ? (
        <DetalleApi key={id ?? ""} id={id ?? ""} />
      ) : !existe ? (
        <NoExiste titulo="Este comunicado no existe" descripcion="El enlace es viejo o está incompleto." volver="/residente/comunicados" etiqueta="Ver comunicados" />
      ) : estado === "error" ? (
        <Banner tone="error" action={<ButtonLink href={`${path}?id=${c.id}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
          No pudimos cargar el comunicado.
        </Banner>
      ) : estado === "cargando" ? (
        <div aria-busy="true" className="flex flex-col gap-4">
          <span className="sr-only">Cargando comunicado</span>
          <Skeleton className="h-8 w-2/3" />
          <Skeleton className="h-32 w-full" />
        </div>
      ) : !disponible ? (
        <Banner tone="info" action={<ButtonLink href="/residente/comunicados" size="sm" variant="secondary">Ver comunicados</ButtonLink>}>
          Este comunicado ya no está disponible. La administración lo retiró.
        </Banner>
      ) : (
        <>
          <PageTitle title={c.titulo} description={`${fechaCorta(c.fecha)}, ${horaCorta(c.fecha)}${c.editado ? " | Editado" : ""}`} />
          <Panel>
            <article className="flex max-w-reading flex-col gap-4">
              <p className="whitespace-pre-line type-body">{c.texto}</p>
              {c.adjunto && (
                <a href="#" className="inline-flex min-h-target items-center gap-2 self-start rounded-md type-label text-primary underline underline-offset-4 hover:bg-surface-hover active:bg-primary-tint">
                  <FilePdf size={20} aria-hidden />
                  {c.adjunto}
                </a>
              )}
            </article>
          </Panel>
          {/* F8: sin comentarios. La conversación va por PQRS. */}
          <p className="flex flex-wrap items-center gap-x-4 gap-y-2 type-body-sm text-text-secondary">
            ¿Tienes una pregunta sobre este comunicado?
            <ButtonLink href="/residente/pqrs/nueva" size="sm" variant="secondary">
              Crear PQRS
            </ButtonLink>
          </p>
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
