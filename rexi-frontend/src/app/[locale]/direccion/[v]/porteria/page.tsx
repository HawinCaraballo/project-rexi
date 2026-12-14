import { Suspense } from "react";
import { notFound } from "next/navigation";
import { Car, Package, UsersThree } from "@phosphor-icons/react/ssr";
import { conjunto, cuposOcupados, visitasAdentro } from "@/data";
import { cx } from "@/lib/format";
import { Buscar } from "../../../porteria/Buscar";
import { encomiendasPorEntregar } from "../../../porteria/encomiendas/datos";
import { MarcoPorteria } from "../../_marco/Marcos";
import { esVariante, estilo } from "../../_marco/variantes";

export const metadata = { title: "Portería | Rexi" };

export function generateStaticParams() {
  return [{ v: "a" }, { v: "b" }];
}

async function Contenido({ params }: { params: Promise<{ v: string }> }) {
  const { v } = await params;
  if (!esVariante(v)) notFound();
  return (
    <MarcoPorteria variante={v} ruta="/porteria">
      <h1 className="sr-only">Buscar en portería</h1>
      <Buscar estado="normal" />
      {/* Lectura rápida del turno: lo que el vigilante necesita sin buscar. */}
      <dl aria-label="Ahora en el conjunto" className={cx("grid grid-cols-1 divide-y-2 divide-divider tablet:grid-cols-3 tablet:divide-x-2 tablet:divide-y-0", estilo[v].tarjeta)}>
        {[
          { label: "Visitantes adentro", valor: String(visitasAdentro().length), icon: UsersThree },
          { label: "Cupos de visitantes", valor: `${cuposOcupados()} de ${conjunto.reglas.cupoParqueaderoVisitantes}`, icon: Car },
          { label: "Encomiendas por entregar", valor: String(encomiendasPorEntregar()), icon: Package },
        ].map((d) => {
          const Icono = d.icon;
          return (
            // Dentro de <dl> cada grupo solo lleva <dt> y <dd>: el ícono va dentro del <dt>.
            <div key={d.label} className="grid grid-cols-[auto_1fr] items-center gap-x-4 gap-y-1 p-card">
              <dt className="contents">
                <Icono size={28} aria-hidden className="row-span-2 shrink-0 text-text-secondary" />
                <span className="type-body-sm text-text-secondary">{d.label}</span>
              </dt>
              <dd className="col-start-2 type-title-2 tabular-nums">{d.valor}</dd>
            </div>
          );
        })}
      </dl>
    </MarcoPorteria>
  );
}

export default function Page(props: { params: Promise<{ v: string }> }) {
  return (
    <Suspense>
      <Contenido {...props} />
    </Suspense>
  );
}
