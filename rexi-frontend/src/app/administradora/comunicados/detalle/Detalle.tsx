"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { FilePdf, PushPin } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import type { Residente } from "@/data";
import { Datum, PageTitle, Panel } from "../../../_wireframes/Shell";
import { alcance, esImportante, textoAudiencia, textoEstadoComunicado, type Comunicado } from "../datos";

const POR_PAGINA = 20;

const columnas: Column<Residente>[] = [
  { key: "unidad", header: "Unidad", mobile: "title", render: (r) => r.unidadId },
  { key: "cuenta", header: "Cuenta", mobile: "status", render: (r) => (r.estadoCuenta === "invitado" ? "Invitación sin aceptar" : "Retirada") },
  { key: "nombre", header: "Residente", render: (r) => r.nombre },
  { key: "rol", header: "Rol", render: (r) => (r.rol === "propietario" ? "Propietario" : "Arrendatario") },
  { key: "telefono", header: "Teléfono", render: (r) => r.telefono },
];

export function Detalle({ comunicado: c, estado }: { comunicado: Comunicado; estado: string }) {
  const router = useRouter();
  const [confirmar, setConfirmar] = useState(false);
  const [trabajando, setTrabajando] = useState(false);
  const [pag, setPag] = useState(1);
  /** E1: retirar o cancelar falló. El diálogo sigue abierto. */
  const [falla, setFalla] = useState(false);
  const { alcanzados, noAlcanzados } = alcance(c.audiencia);
  const programado = c.estado === "programado";

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href={`/administradora/comunicados/detalle?id=${c.id}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar el comunicado.
      </Banner>
    );
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={`/administradora/comunicados/detalle?id=${c.id}`} />;
  if (estado === "cargando")
    return (
      <div aria-busy="true" className="flex flex-col gap-4">
        <span className="sr-only">Cargando comunicado</span>
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="h-32 w-full" />
      </div>
    );

  return (
    <>
      <PageTitle
        title={c.titulo}
        aside={
          c.estado !== "retirado" ? (
            <div className="flex flex-wrap gap-2">
              <ButtonLink href={`/administradora/comunicados/nuevo?id=${c.id}`} variant="secondary">
                Editar
              </ButtonLink>
              <Button variant="danger-outline" onClick={() => setConfirmar(true)}>
                {programado ? "Cancelar programación" : "Retirar"}
              </Button>
            </div>
          ) : undefined
        }
      />
      {c.estado === "retirado" && <Banner tone="info">Retirado. Los residentes ya no lo ven; aquí queda lo que se publicó.</Banner>}

      <Panel>
        <dl className={c.estado === "publicado" ? "grid grid-cols-2 gap-4 tablet:grid-cols-3 desktop:grid-cols-5" : "grid grid-cols-2 gap-4 tablet:grid-cols-4"}>
          <Datum label="Estado">{c.editado ? `${textoEstadoComunicado[c.estado]}, editado` : textoEstadoComunicado[c.estado]}</Datum>
          <Datum label={programado ? "Se publica" : "Publicado"} numeric>{`${fechaCorta(c.fecha)}, ${horaCorta(c.fecha)}`}</Datum>
          <Datum label="Para">{textoAudiencia(c.audiencia)}</Datum>
          <Datum label="Por">{c.autor}</Datum>
          {c.estado === "publicado" && (
            <Datum label="Lo leyeron" numeric>
              {c.leidoPor.length} de {alcanzados.length}
            </Datum>
          )}
        </dl>
        {esImportante(c) && (
          <p className="flex items-center gap-2 type-body-sm text-text-secondary">
            <PushPin size={16} aria-hidden className="shrink-0 text-primary" />
            Importante, fijo en Inicio hasta el {fechaCorta(c.importanteHasta!)}
          </p>
        )}
        <p className="max-w-reading whitespace-pre-line type-body">{c.texto}</p>
        {c.adjunto && (
          <a href="#" className="inline-flex min-h-target items-center gap-2 self-start rounded-md type-label text-primary underline underline-offset-4 hover:bg-surface-hover active:bg-primary-tint">
            <FilePdf size={20} aria-hidden />
            {c.adjunto}
          </a>
        )}
      </Panel>

      {c.estado !== "retirado" && (
        <section aria-labelledby="no-alcanzados" className="flex flex-col gap-4">
          <div className="flex flex-col gap-1">
            <h2 id="no-alcanzados" className="type-title-3">
              {programado ? "No lo van a recibir" : "No lo recibieron"}
            </h2>
            <p className="type-body-sm text-text-secondary">No tienen cuenta activa. Avísales por otro medio.</p>
          </div>
          <DataTable
            caption="Residentes sin cuenta activa en la audiencia"
            columns={columnas}
            rows={pagina(noAlcanzados, pag, POR_PAGINA)}
            rowKey={(r) => r.id}
            empty={<EmptyState title="Todos tienen cuenta activa" description="Lo reciben todos los residentes de la audiencia." />}
          />
          <Pagination page={pag} pageSize={POR_PAGINA} total={noAlcanzados.length} onChange={setPag} label="Páginas de no alcanzados" />
        </section>
      )}

      <Dialog
        open={confirmar}
        onOpenChange={(o) => {
          setConfirmar(o);
          setFalla(false);
        }}
        title={programado ? "¿Cancelar la programación?" : `¿Retirar «${c.titulo}»?`}
        description={programado ? "No se publicará. Puedes crearlo de nuevo cuando quieras." : "Los residentes dejan de verlo. No se borra, queda en «Retirados»."}
        footer={
          <>
            <Button variant="danger" loading={trabajando} onClick={() => {
              setTrabajando(true);
              setFalla(false);
              if (estado === "error-accion")
                return setTimeout(() => {
                  setTrabajando(false);
                  setFalla(true);
                }, 800);
              setTimeout(() => router.push(`/administradora/comunicados?hecho=${programado ? "cancelado" : "retirado"}`), 800);
            }}>
              {programado ? "Cancelar programación" : "Retirar"}
            </Button>
            <Button variant="ghost" onClick={() => {
              setConfirmar(false);
              setFalla(false);
            }}>
              {programado ? "Mantenerla" : "Mantenerlo"}
            </Button>
          </>
        }
      >
        {falla ? <ErrorAccion que={programado ? "cancelar la programación" : "retirar el comunicado"} /> : null}
      </Dialog>
    </>
  );
}
