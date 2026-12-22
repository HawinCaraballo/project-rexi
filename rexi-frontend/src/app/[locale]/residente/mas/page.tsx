import { Suspense } from "react";
import { Link } from "@/i18n/navigation";
import { Car, CaretRight, ChatCircleText, ChatsCircle, Files, Gavel, HouseLine, ListChecks, Megaphone, Warning, Wrench } from "@phosphor-icons/react/ssr";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { Idioma } from "@/components/ui/Idioma";
import { rolDe, roles, viveAhi } from "../rol";

export const metadata = { title: "Más | Rexi" };

const path = "/residente/mas";

/** Destinos de menos uso del residente, detrás de «Más» en el menú inferior. `vive`: solo para quien vive en la unidad (F6). */
const destinos = [
  { href: "/residente/hogar", label: "Mi hogar", icon: HouseLine, vive: false },
  { href: "/residente/vehiculos", label: "Mis vehículos", icon: Car, vive: true },
  { href: "/residente/comunicados", label: "Comunicados", icon: Megaphone, vive: false },
  { href: "/residente/pqrs", label: "PQRS", icon: ChatCircleText, vive: true },
  { href: "/residente/multas", label: "Multas", icon: Gavel, vive: false },
  { href: "/residente/encuestas", label: "Encuestas", icon: ListChecks, vive: true },
  { href: "/residente/mantenimiento", label: "Mantenimiento", icon: Wrench, vive: false },
  { href: "/residente/novedades", label: "Novedades", icon: Warning, vive: false },
  { href: "/residente/documentos", label: "Documentos", icon: Files, vive: false },
  { href: "/residente/asistente", label: "Pregunta por el reglamento", icon: ChatsCircle, vive: false },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const rol = rolDe(param(await searchParams, "rol"));
  // E6: Más oculta lo que el rol no usa. El propietario que no vive solo ve su hogar (arrendatarios) y los comunicados.
  const visibles = destinos.filter((d) => !d.vive || viveAhi(rol));
  return (
    <Shell surface="residente" current={path} states={<StateBar path={path} name="rol" label="Rol" current={rol} options={roles} />}>
      <PageTitle title="Más" />
      <ul className="flex flex-col rounded-lg bg-surface shadow-card px-card">
        {visibles.map((d) => {
          const Icono = d.icon;
          return (
            <li key={d.href} className="border-b-2 border-divider last:border-0">
              <Link href={d.href} className="group -mx-2 flex min-h-14 items-center gap-3 rounded-md px-2 type-body hover:bg-surface-hover active:bg-primary-tint">
                <Icono size={24} aria-hidden className="shrink-0 text-text-secondary" />
                <span className="flex-1">{d.label}</span>
                <CaretRight size={20} aria-hidden className="text-text-tertiary group-hover:text-text" />
              </Link>
            </li>
          );
        })}
      </ul>
      <div className="self-start">
        <Idioma />
      </div>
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
