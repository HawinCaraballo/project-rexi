"use client";

import { Estado } from "@/components/ui/Estado";
import { Plus } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { PageTitle } from "@/app/_wireframes/Shell";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyComplexes } from "@/modules/residential/hooks/useResidential";
import type { StructureStatus } from "@/modules/residential/types";
import { destino, misConjuntos, textoEstadoConjunto, type EstadoConjunto, type MiConjunto } from "./datos";

const estadoDe: Record<StructureStatus, EstadoConjunto> = { ready: "listo", empty: "sin-estructura", unbalanced: "coeficientes" };

/** Con la API, «Entrar» lleva a la estructura de ese conjunto y lo deja como activo. */
const destinoDe = (c: MiConjunto) => (USE_DEMO_DATA ? destino[c.estado] : `/administradora/estructura?conjunto=${c.id}`);

const columnas: Column<MiConjunto>[] = [
  { key: "nombre", header: "Conjunto", mobile: "title", render: (c) => c.nombre },
  {
    key: "estado",
    header: "Estructura",
    mobile: "status",
    render: (c) => <Estado tono={c.estado === "listo" ? "bien" : "espera"}>{textoEstadoConjunto[c.estado]}</Estado>,
  },
  { key: "ciudad", header: "Ciudad", render: (c) => c.ciudad },
  { key: "unidades", header: "Unidades", numeric: true, render: (c) => c.unidades },
];

export function Conjuntos({ estado }: { estado: string }) {
  if (!USE_DEMO_DATA) return <ConjuntosApi />;
  return <VistaConjuntos estado={estado} filas={estado === "vacio" ? [] : misConjuntos} />;
}

/** A0 con datos reales (E01 › CU-1.01.01). */
function ConjuntosApi() {
  const lista = useMyComplexes(useRequireSession());
  const filas: MiConjunto[] = (lista.data ?? []).map((c) => ({ id: c.id, nombre: c.name, ciudad: c.city, unidades: c.units, estado: estadoDe[c.structureStatus] }));
  return <VistaConjuntos estado={lista.isError ? "error" : lista.isPending ? "cargando" : "normal"} filas={filas} reintentar={() => void lista.refetch()} />;
}

function VistaConjuntos({ estado, filas, reintentar }: { estado: string; filas: MiConjunto[]; reintentar?: () => void }) {
  const crear = (
    <ButtonLink href="/administradora/conjuntos/nuevo" icon={Plus} block>
      Crear conjunto
    </ButtonLink>
  );

  return (
    <>
      <PageTitle title="Mis conjuntos" description="Elige el conjunto con el que vas a trabajar." aside={filas.length > 0 && estado !== "error" ? crear : undefined} />
      {estado === "error" ? (
        <Banner
          tone="error"
          action={
            reintentar ? (
              <Button size="sm" variant="secondary" onClick={reintentar}>
                Reintentar
              </Button>
            ) : (
              <ButtonLink href="/administradora/conjuntos" size="sm" variant="secondary">
                Reintentar
              </ButtonLink>
            )
          }
        >
          No se pudieron cargar tus conjuntos. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <DataTable pageSize={20}
          caption="Mis conjuntos"
          columns={columnas}
          rows={filas}
          loading={estado === "cargando"}
          rowKey={(c) => c.id}
          rowHref={destinoDe}
          actions={(c) => (
            <ButtonLink href={destinoDe(c)} size="sm" variant="ghost">
              Entrar <span className="sr-only">a {c.nombre}</span>
            </ButtonLink>
          )}
          empty={<EmptyState title="Aún no tienes conjuntos" description="Crea el primero y después carga sus torres y unidades." action={crear} />}
        />
      )}
    </>
  );
}
