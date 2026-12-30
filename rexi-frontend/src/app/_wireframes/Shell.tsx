import { createElement, type ReactNode } from "react";
import { useTranslations } from "next-intl";
import { Estado, tonoDeEstado } from "@/components/ui/Estado";
import { iconoDeSeccion } from "@/components/ui/iconos";
import type { Icon as IconType } from "@phosphor-icons/react";
import { Link } from "@/i18n/navigation";
import { Guardia } from "@/modules/auth/components/Guardia";
import { Campana } from "@/modules/notifications/components/Campana";
import { AvisoCaseta } from "@/modules/gate/components/AvisoCaseta";
import { SigueSinConexion } from "@/modules/gate/components/SigueSinConexion";
import { ExigeTurno } from "@/modules/gate/components/ExigeTurno";
import { ROLES_POR_SUPERFICIE, type SuperficieProtegida } from "@/modules/auth/superficies";
import {
  ArrowLeft,
  Buildings,
  CalendarBlank,
  CaretDown,
  Car,
  ChatCircleText,
  Clock,
  Coins,
  CurrencyCircleDollar,
  DotsThreeCircle,
  FileText,
  Files,
  Gavel,
  HandCoins,
  House,
  ListChecks,
  Warning,
  Wrench,
  MagnifyingGlass,
  Megaphone,
  Package,
  QrCode,
  Receipt,
  Scales,
  ShieldCheck,
  SquareHalf,
  SquaresFour,
  UserGear,
  UsersThree,
  Wallet,

} from "@phosphor-icons/react/ssr";
import { cx } from "@/lib/format";
import { USE_DEMO_DATA } from "@/lib/constants";
import { MenuPerfil } from "@/modules/auth/components/MenuPerfil";
import { NombreConjunto, TurnoPorteria } from "./Conjunto";
import { SelectorConjunto } from "./SelectorConjunto";
import { MenuMovil } from "./MenuMovil";

export type Surface = "administradora" | "porteria" | "residente" | "acceso" | "porteria-acceso";

/** `label` y `grupo` son claves de `nav` en src/i18n/messages. */
type Item = { href: string; label: string; icon: typeof House };

/** Barra lateral de la administradora: grupos que se pliegan, con solo el grupo en uso abierto (CEO, 2026-12-29). */
const navAdministradora: { grupo?: string; items: Item[] }[] = [
  { items: [{ href: "/administradora", label: "home", icon: SquaresFour }] },
  {
    grupo: "groupFinance",
    items: [
      { href: "/administradora/cuotas/generar", label: "fees", icon: CurrencyCircleDollar },
      { href: "/administradora/cuotas/extraordinarias", label: "extraordinaryFees", icon: HandCoins },
      { href: "/administradora/gastos", label: "expenses", icon: Coins },
      { href: "/administradora/cuotas/comprobantes", label: "receipts", icon: Receipt },
      { href: "/administradora/cuotas/estado-de-cuenta", label: "accountStatement", icon: Wallet },
    ],
  },
  {
    // PQRS, Mantenimiento y Novedades se parecen pero son cosas distintas: siguen separadas.
    grupo: "groupRequests",
    items: [
      { href: "/administradora/pqrs", label: "requests", icon: ChatCircleText },
      { href: "/administradora/mantenimiento", label: "maintenance", icon: Wrench },
      { href: "/administradora/novedades", label: "incidents", icon: Warning },
      { href: "/administradora/multas", label: "fines", icon: Gavel },
    ],
  },
  {
    grupo: "groupCommunity",
    items: [
      { href: "/administradora/residentes", label: "residents", icon: UsersThree },
      { href: "/administradora/comunicados", label: "announcements", icon: Megaphone },
      { href: "/administradora/encuestas", label: "surveys", icon: ListChecks },
      { href: "/administradora/documentos", label: "documents", icon: Files },
    ],
  },
  {
    grupo: "groupAccess",
    items: [
      { href: "/administradora/reservas", label: "bookings", icon: CalendarBlank },
      { href: "/administradora/vehiculos", label: "vehicles", icon: Car },
      { href: "/administradora/porteria", label: "gate", icon: ShieldCheck },
    ],
  },
  {
    grupo: "groupComplex",
    items: [
      { href: "/administradora/conjuntos", label: "myComplexes", icon: Buildings },
      { href: "/administradora/estructura", label: "structure", icon: SquareHalf },
      { href: "/administradora/usuarios", label: "users", icon: UserGear },
      { href: "/administradora/reglas", label: "rules", icon: Scales },
      { href: "/administradora/informes/asamblea", label: "assemblyReport", icon: FileText },
    ],
  },
];

/** Menú inferior del residente: cuatro destinos y «Más» para lo de menos uso. */
const navResidente: Item[] = [
  { href: "/residente/inicio", label: "home", icon: House },
  { href: "/residente/mi-cuenta", label: "myAccount", icon: Wallet },
  { href: "/residente/visitantes", label: "visitors", icon: QrCode },
  { href: "/residente/reservas", label: "bookings", icon: CalendarBlank },
  { href: "/residente/mas", label: "more", icon: DotsThreeCircle },
];

/** Portería: lo de uso continuo (*Supuesto*) va en la barra inferior del celular; el resto, en «Más». Desde tablet se ven todos arriba. */
const principalesPorteria: Item[] = [
  { href: "/porteria", label: "search", icon: MagnifyingGlass },
  { href: "/porteria/adentro", label: "inside", icon: UsersThree },
  { href: "/porteria/encomiendas", label: "packages", icon: Package },
];
export const masPorteria: Item[] = [
  { href: "/porteria/novedades", label: "incidents", icon: Warning },
  { href: "/porteria/multas", label: "fines", icon: Gavel },
  { href: "/porteria/bitacora", label: "log", icon: Clock },
];
const navPorteria = [...principalesPorteria, ...masPorteria];
const navPorteriaCelular: Item[] = [...principalesPorteria, { href: "/porteria/mas", label: "more", icon: DotsThreeCircle }];

/** Inicios de superficie: solo se marcan en su propia pantalla, no en las que no están en el menú (Notificaciones). */
const INICIOS = ["/administradora", "/porteria"];

/** El destino activo es el más largo que coincide con la ruta actual. */
function activo(items: Item[], current: string) {
  const ruta = current.split("?")[0];
  return items.filter((i) => ruta === i.href || (!INICIOS.includes(i.href) && ruta.startsWith(`${i.href}/`))).toSorted((a, b) => b.href.length - a.href.length)[0]?.href;
}

/** Marcador de la marca. *Dato pendiente:* logo de Rexi. En la demo lleva al selector de perfil. */
function Marca({ claro }: { claro?: boolean }) {
  const t = useTranslations("shell");
  return (
    <Link href="/" className="-mx-2 flex min-h-target items-center gap-3 rounded-md px-2 hover:opacity-80">
      <span aria-hidden className={cx("flex size-8 items-center justify-center rounded-md font-display text-md font-bold", claro ? "bg-secondary-tint text-primary" : "bg-primary text-on-primary")}>
        R
      </span>
      <span className="font-display text-lg font-bold">
        Rexi<span className="sr-only">: {t("changeProfile")}</span>
      </span>
    </Link>
  );
}

/** Selección solo con relleno, peso e ícono lleno (13,32:1). Sin raya de color al lado (ui-craft-audit S1). */
function DestinoLateral({ item, on }: { item: Item; on: boolean }) {
  const tn = useTranslations("nav");
  const Icono = item.icon;
  return (
    <Link
      href={item.href}
      aria-current={on ? "page" : undefined}
      className={cx("flex min-h-10 items-center gap-3 rounded-md px-3 type-label", on ? "bg-primary-tint font-semibold text-primary" : "text-on-primary/80 hover:bg-white/10 hover:text-on-primary")}
    >
      <Icono size={20} weight={on ? "fill" : "regular"} aria-hidden />
      {tn(item.label)}
    </Link>
  );
}

/**
 * Los grupos son <details> con el mismo `name`: el navegador cierra uno al abrir otro, sin JavaScript.
 * El `name` lleva `id` (la barra fija y el menú de celular pueden estar a la vez) y la ruta: al navegar, Next deja
 * la pantalla anterior oculta en la página y sus grupos cerrarían los de la nueva.
 */
function Lateral({ current, id }: { current: string; id: string }) {
  const tn = useTranslations("nav");
  const sel = activo(navAdministradora.flatMap((g) => g.items), current);
  return (
    <div data-surface="dark" className="flex flex-1 flex-col gap-6 px-4 py-6">
      <div className="px-2">
        <Marca claro />
      </div>
      <nav aria-label={tn("surfaceAdmin")} className="flex flex-col gap-2">
        {navAdministradora.map((g) => {
          const destinos = g.items.map((item) => <DestinoLateral key={item.href} item={item} on={item.href === sel} />);
          if (!g.grupo) return destinos;
          const enUso = g.items.some((item) => item.href === sel);
          return (
            <details key={g.grupo} name={`${id}:${current}`} open={enUso} className="group">
              <summary className={cx("flex min-h-10 cursor-pointer list-none items-center justify-between gap-3 rounded-md px-3 type-label hover:bg-white/10 [&::-webkit-details-marker]:hidden", enUso ? "text-on-primary" : "text-on-primary/80 hover:text-on-primary")}>
                {tn(g.grupo)}
                <CaretDown size={16} aria-hidden className="shrink-0 transition-transform group-open:rotate-180 motion-reduce:transition-none" />
              </summary>
              <div className="flex flex-col gap-1 pt-1 pb-2">{destinos}</div>
            </details>
          );
        })}
      </nav>
    </div>
  );
}

/** Menú inferior de la app: residente, y portería en celular. */
function MenuInferior({ items, sel, label, className, ancho }: { items: Item[]; sel?: string; label: string; className?: string; ancho: string }) {
  const tn = useTranslations("nav");
  return (
    <nav aria-label={label} className={cx("fixed inset-x-0 bottom-0 z-(--z-sticky) bg-surface shadow-floating", className)}>
      <ul className={cx("mx-auto grid auto-cols-fr grid-flow-col", ancho)}>
        {items.map((item) => {
          const on = item.href === sel;
          const Icono = item.icon;
          return (
            <li key={item.href}>
              <Link
                href={item.href}
                aria-current={on ? "page" : undefined}
                className={cx("flex min-h-16 flex-col items-center justify-center gap-1 text-center type-caption", on ? "font-semibold text-primary" : "text-text-secondary hover:text-text")}
              >
                <Icono size={24} weight={on ? "fill" : "regular"} aria-hidden />
                {tn(item.label)}
              </Link>
            </li>
          );
        })}
      </ul>
    </nav>
  );
}

function Volver({ href }: { href: string }) {
  const t = useTranslations("shell");
  return (
    <Link href={href} className="-ml-2 inline-flex min-h-target items-center gap-2 self-start rounded-md px-2 type-label text-primary hover:bg-surface">
      <ArrowLeft size={20} aria-hidden />
      {t("back")}
    </Link>
  );
}

/** Marco de la superficie, protegido por rol cuando hay API (las superficies de acceso son públicas). */
export function Shell(props: { surface: Surface; current: string; back?: string; states?: ReactNode; children: ReactNode }) {
  const marco = props.surface === "porteria" && !USE_DEMO_DATA ? <SigueSinConexion actual={props.current}><Marco {...props} /></SigueSinConexion> : <Marco {...props} />;
  return props.surface in ROLES_POR_SUPERFICIE ? <Guardia superficie={props.surface as SuperficieProtegida}>{props.surface === "porteria" && <ExigeTurno />}{marco}</Guardia> : marco;
}

/**
 * Marco de las pantallas en la dirección B: barra lateral azul noche en la administradora,
 * app con menú inferior en el residente y barra oscura con destinos grandes en portería.
 * `states` es el control del prototipo (escenarios y estados); no es parte del producto.
 */
export function Marco({
  surface,
  current,
  back = "/",
  states: estados,
  children,
}: {
  surface: Surface;
  current: string;
  back?: string;
  states?: ReactNode;
  children: ReactNode;
}) {
  // Con la API, la barra de escenarios del prototipo no se muestra: los datos son reales.
  const states = USE_DEMO_DATA ? estados : null;
  const t = useTranslations("shell");
  const tn = useTranslations("nav");
  const volver = back !== "/" ? <Volver href={back} /> : null;

  if (surface === "administradora")
    return (
      <div className="flex min-h-full fondo-lienzo">
        <aside className="sticky top-0 hidden h-dvh w-64 shrink-0 flex-col overflow-y-auto bg-primary text-on-primary desktop:flex">
          <Lateral current={current} id="menu-lateral" />
        </aside>
        <div className="flex min-w-0 flex-1 flex-col">
          <header className="sticky top-0 z-(--z-sticky) flex min-h-16 items-center gap-3 bg-surface px-page">
            <MenuMovil claseLateral="bg-primary text-on-primary">
              <Lateral current={current} id="menu-celular" />
            </MenuMovil>
            <SelectorConjunto seccion={activo(navAdministradora.flatMap((g) => g.items), current) ?? "/administradora"} />
            <label className="ml-auto hidden min-h-10 w-80 items-center gap-2 rounded-md border-2 border-border-control bg-surface px-3 has-focus-visible:border-primary has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-focus tablet:flex">
              <MagnifyingGlass size={20} aria-hidden className="text-text-tertiary" />
              <span className="sr-only">{t("search")}</span>
              <input type="search" placeholder={t("searchPlaceholder")} className="min-w-0 flex-1 bg-transparent type-body-sm outline-none placeholder:text-text-tertiary" />
            </label>
            <span className="ml-auto tablet:ml-0">
              <Campana href="/administradora/notificaciones" />
            </span>
            <MenuPerfil superficie="administradora" />
          </header>
          {states}
          <main className="mx-auto flex w-full max-w-content flex-1 flex-col gap-6 px-page pt-6 pb-12 tablet:pt-8">
            {volver}
            {children}
          </main>
        </div>
      </div>
    );

  if (surface === "residente") {
    const sel = activo(navResidente, current) ?? "/residente/mas";
    return (
      // --bottom-nav: la barra de acciones de los formularios se apoya sobre el menú inferior, sin taparlo.
      <div className="flex min-h-dvh flex-col fondo-lienzo [--bottom-nav:64px] tablet:[--bottom-nav:0px]">
        <header className="sticky top-0 z-(--z-sticky) bg-surface shadow-floating">
          <div className="mx-auto flex min-h-16 max-w-residente items-center gap-3 px-page">
            <Marca />
            <NombreConjunto className="ml-auto truncate type-body-sm text-text-secondary" />
            <Campana href="/residente/notificaciones" />
            <MenuPerfil superficie="residente" />
          </div>
        </header>
        {states}
        <main className="mx-auto flex w-full max-w-residente flex-1 flex-col gap-6 px-page pt-6 pb-28">
          {volver}
          {children}
        </main>
        <MenuInferior items={navResidente} sel={sel} label={tn("surfaceResident")} ancho="max-w-residente" />
      </div>
    );
  }

  if (surface === "porteria") {
    // Las listas (tablas) usan el ancho completo; 720 queda para Buscar y los formularios.
    const listasPorteria = ["/porteria/adentro", "/porteria/bitacora", "/porteria/encomiendas"];
    const sel = activo(navPorteria, current);
    const enBarra = principalesPorteria.some((i) => i.href === sel) ? sel : "/porteria/mas";
    return (
      <div className="flex min-h-dvh flex-col fondo-lienzo [--bottom-nav:64px] tablet:[--bottom-nav:0px]">
        <header data-surface="dark" className="bg-primary-strong text-on-primary">
          <div className="mx-auto flex max-w-content flex-wrap items-center gap-x-6 gap-y-2 px-page py-3">
            <Marca claro />
            <nav aria-label={tn("surfaceGuard")} className="order-last -mx-2 hidden w-full gap-1 overflow-x-auto tablet:flex desktop:order-none desktop:w-auto">
              {navPorteria.map((d) => {
                const on = d.href === sel;
                const Icono = d.icon;
                return (
                  <Link
                    key={d.href}
                    href={d.href}
                    aria-current={on ? "page" : undefined}
                    className={cx("inline-flex min-h-target shrink-0 items-center gap-2 rounded-md px-2 type-label desktop:px-3", on ? "bg-primary-tint font-semibold text-primary" : "text-on-primary/80 hover:bg-white/10 hover:text-on-primary")}
                  >
                    <Icono size={20} weight={on ? "fill" : "regular"} aria-hidden />
                    {tn(d.label)}
                  </Link>
                );
              })}
            </nav>
            {/* F9: en portería el encabezado nombra al vigilante de turno; todo queda a su nombre. */}
            <div className="ml-auto flex min-w-0 items-center gap-3">
              <TurnoPorteria />
              <MenuPerfil superficie="porteria" />
            </div>
          </div>
        </header>
        {states}
        <main className={cx("mx-auto flex w-full flex-1 flex-col gap-6 px-page pt-8 pb-28 tablet:pb-12", listasPorteria.includes(current) ? "max-w-content" : "max-w-porteria")}>
          {volver}
          {!USE_DEMO_DATA && <AvisoCaseta pantalla={current} />}
          {children}
        </main>
        <MenuInferior items={navPorteriaCelular} sel={enBarra} label={tn("surfaceGuard")} ancho="max-w-porteria" className="tablet:hidden" />
      </div>
    );
  }

  // Antes de iniciar sesión (residente o vigilante): solo la marca y el conjunto.
  const ancho = surface === "acceso" ? "max-w-residente" : "max-w-porteria";
  return (
    <div className="flex min-h-dvh flex-col fondo-lienzo">
      <header className="bg-surface">
        <div className={cx("mx-auto flex min-h-16 items-center gap-3 px-page", ancho)}>
          <Marca />
          <NombreConjunto className="ml-auto truncate type-body-sm text-text-secondary" />
        </div>
      </header>
      {states}
      <main className={cx("mx-auto flex w-full flex-1 flex-col gap-6 px-page pt-8 pb-12", ancho)}>
        {volver}
        {children}
      </main>
    </div>
  );
}

export function PageTitle({ title, description, aside }: { title: string; description?: ReactNode; aside?: ReactNode }) {
  return (
    // Acción principal arriba a la derecha, a la altura del título (CEO, 2026-12-14). En celular va debajo.
    <div className="flex flex-col gap-4 tablet:flex-row tablet:items-start tablet:justify-between">
      <div className="flex flex-col gap-1">
        <h1 className="type-title-1">{title}</h1>
        {description && <p className="max-w-reading type-body text-text-secondary">{description}</p>}
      </div>
      {aside}
    </div>
  );
}

/** Caja de sección: un solo tratamiento (relleno blanco sobre el lienzo gris), para títulos y formularios. Las tablas no van dentro. */
export function Panel({ title, icon, children, className }: { title?: string; icon?: IconType | false; children: ReactNode; className?: string }) {
  // Punto 4: el título lleva el ícono de su sección (`iconoDeSeccion`), o el que se pase; `false` lo quita.
  const Icono = icon === false ? undefined : (icon ?? (title ? iconoDeSeccion(title) : undefined));
  return (
    <section className={cx("flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card", className)}>
      {title && (
        <h2 className="flex items-center gap-2 type-title-3">
          {Icono && createElement(Icono, { size: 24, "aria-hidden": true, className: "shrink-0 text-text-secondary" })}
          {title}
        </h2>
      )}
      {children}
    </section>
  );
}

/** Dato con su etiqueta, para resúmenes. */
export function Datum({ label, children, strong, numeric }: { label: string; children: ReactNode; strong?: boolean; numeric?: boolean }) {
  return (
    <div className="flex flex-col gap-1">
      <dt className="type-caption text-text-tertiary">{label}</dt>
      {/* Punto 3: el dato «Estado» en texto lleva el chip de color e ícono, como en las tablas. */}
      <dd className={cx(numeric && "tabular-nums", strong ? "type-title-2" : "type-body")}>{label === "Estado" && typeof children === "string" && tonoDeEstado(children) ? <Estado>{children}</Estado> : children}</dd>
    </div>
  );
}
