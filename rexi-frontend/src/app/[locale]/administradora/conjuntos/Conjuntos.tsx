"use client";

import { Estado } from "@/components/ui/Estado";
import { Plus } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { PageTitle } from "@/app/_wireframes/Shell";
import { destino, misConjuntos, textoEstadoConjunto, type MiConjunto } from "./datos";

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
  const filas = estado === "vacio" ? [] : misConjuntos;
  const crear = (
    <ButtonLink href="/administradora/conjuntos/nuevo" icon={Plus} block>
      Crear conjunto
    </ButtonLink>
  );

  return (
    <>
      <PageTitle title="Mis conjuntos" description="Elige el conjunto con el que vas a trabajar." aside={filas.length > 0 && estado !== "error" ? crear : undefined} />
      {estado === "error" ? (
        <Banner tone="error" action={<ButtonLink href="/administradora/conjuntos" size="sm" variant="secondary">Reintentar</ButtonLink>}>
          No se pudieron cargar tus conjuntos. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <DataTable pageSize={20}
          caption="Mis conjuntos"
          columns={columnas}
          rows={filas}
          loading={estado === "cargando"}
          rowKey={(c) => c.id}
          rowHref={(c) => destino[c.estado]}
          actions={(c) => (
            <ButtonLink href={destino[c.estado]} size="sm" variant="ghost">
              Entrar <span className="sr-only">a {c.nombre}</span>
            </ButtonLink>
          )}
          empty={<EmptyState title="Aún no tienes conjuntos" description="Crea el primero y después carga sus torres y unidades." action={crear} />}
        />
      )}
    </>
  );
}
