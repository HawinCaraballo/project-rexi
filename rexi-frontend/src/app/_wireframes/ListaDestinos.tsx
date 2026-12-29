import { CaretRight } from "@phosphor-icons/react/ssr";
import type { Icon } from "@phosphor-icons/react";
import { Link } from "@/i18n/navigation";

export type Destino = { href: string; label: string; icon: Icon };

/** Lista de destinos de «Más»: una tarjeta por grupo, con su título si lo tiene. */
export function ListaDestinos({ titulo, destinos }: { titulo?: string; destinos: Destino[] }) {
  return (
    <section className="flex flex-col gap-2">
      {titulo && <h2 className="type-title-3">{titulo}</h2>}
      <ul className="flex flex-col rounded-lg bg-surface shadow-card px-card">
        {destinos.map(({ href, label, icon: Icono }) => (
          <li key={href} className="border-b-2 border-divider last:border-0">
            <Link href={href} className="group -mx-2 flex min-h-14 items-center gap-3 rounded-md px-2 type-body hover:bg-surface-hover active:bg-primary-tint">
              <Icono size={24} aria-hidden className="shrink-0 text-text-secondary" />
              <span className="flex-1">{label}</span>
              <CaretRight size={20} aria-hidden className="text-text-tertiary group-hover:text-text" />
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
}
