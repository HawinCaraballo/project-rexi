import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { Car, ChatCircleText, ChatsCircle, Files, Gavel, HouseLine, ListChecks, Megaphone, Warning, Wrench } from "@phosphor-icons/react/ssr";
import { ListaDestinos } from "@/app/_wireframes/ListaDestinos";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { rolDe, roles, viveAhi } from "../rol";

export const metadata = { title: "Más | Rexi" };

const path = "/residente/mas";

/** Destinos de menos uso del residente, agrupados (CEO, 2026-12-29). `vive`: solo para quien vive en la unidad (F6). */
const grupos = [
  {
    titulo: "groupUnit",
    destinos: [
      { href: "/residente/hogar", label: "home", icon: HouseLine, vive: false },
      { href: "/residente/vehiculos", label: "vehicles", icon: Car, vive: true },
      { href: "/residente/multas", label: "fines", icon: Gavel, vive: false },
    ],
  },
  {
    titulo: "groupRequests",
    destinos: [
      { href: "/residente/pqrs", label: "requests", icon: ChatCircleText, vive: true },
      { href: "/residente/mantenimiento", label: "maintenance", icon: Wrench, vive: false },
      { href: "/residente/novedades", label: "incidents", icon: Warning, vive: false },
    ],
  },
  {
    titulo: "groupComplex",
    destinos: [
      { href: "/residente/comunicados", label: "announcements", icon: Megaphone, vive: false },
      { href: "/residente/encuestas", label: "surveys", icon: ListChecks, vive: true },
      { href: "/residente/documentos", label: "documents", icon: Files, vive: false },
      { href: "/residente/asistente", label: "assistant", icon: ChatsCircle, vive: false },
    ],
  },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const rol = rolDe(param(await searchParams, "rol"));
  const t = await getTranslations("residentMore");
  return (
    <Shell surface="residente" current={path} states={<StateBar path={path} name="rol" label="Rol" current={rol} options={roles} />}>
      <PageTitle title={t("title")} />
      {/* E6: Más oculta lo que el rol no usa, y el grupo que se quede vacío. */}
      {grupos.map((g) => {
        const visibles = g.destinos.filter((d) => !d.vive || viveAhi(rol));
        return visibles.length > 0 && <ListaDestinos key={g.titulo} titulo={t(g.titulo)} destinos={visibles.map((d) => ({ href: d.href, icon: d.icon, label: t(d.label) }))} />;
      })}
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
