import type { ReactNode } from "react";
import { Link } from "@/i18n/navigation";
import {
  Bell,
  Buildings,
  CalendarBlank,
  Car,
  CaretUpDown,
  ChatCircleText,
  FileText,
  House,
  MagnifyingGlass,
  Megaphone,
  Package,
  QrCode,
  Receipt,
  Scales,
  ShieldCheck,
  SquaresFour,
  UsersThree,
  Wallet,
  CurrencyCircleDollar,
  ListChecks,
  Clock,
} from "@phosphor-icons/react/ssr";
import { conjunto } from "@/data";
import { cx } from "@/lib/format";
import { deTurno } from "../../administradora/porteria/datos";
import { MenuMovil } from "@/app/_wireframes/MenuMovil";
import { estilo, variantes, type Variante } from "./variantes";

const NOMBRE_CONJUNTO = conjunto.nombre.replace("Conjunto Residencial ", "");

/** Control del prototipo para comparar las dos direcciones. No es parte del producto. */
export function CambiarVariante({ variante, ruta }: { variante: Variante; ruta: string }) {
  return (
    <nav aria-label="Dirección visual" className="border-b-2 border-dashed border-border-control bg-surface-subtle">
      <div className="flex min-h-target flex-wrap items-center gap-x-4 px-page type-body-sm">
        <span className="text-text-tertiary">Dirección</span>
        {variantes.map((v) => (
          <Link
            key={v.value}
            href={`/direccion/${v.value}${ruta}`}
            aria-current={v.value === variante ? "page" : undefined}
            className={cx("inline-flex min-h-target items-center", v.value === variante ? "text-text underline decoration-2 underline-offset-8" : "text-text-secondary hover:text-text")}
          >
            {v.nombre}
          </Link>
        ))}
      </div>
    </nav>
  );
}

type Item = { href: string; label: string; icon: typeof House };

function navAdministradora(v: Variante): { grupo?: string; items: Item[] }[] {
  const d = `/direccion/${v}/administradora`;
  return [
    { items: [{ href: d, label: "Inicio", icon: SquaresFour }] },
    {
      grupo: "Finanzas",
      items: [
        { href: "/administradora/cuotas/generar", label: "Cuotas", icon: CurrencyCircleDollar },
        { href: `${d}/comprobantes`, label: "Comprobantes", icon: Receipt },
        { href: "/administradora/cuotas/estado-de-cuenta", label: "Estado de cuenta", icon: Wallet },
      ],
    },
    {
      grupo: "Comunidad",
      items: [
        { href: "/administradora/residentes", label: "Residentes", icon: UsersThree },
        { href: "/administradora/comunicados", label: "Comunicados", icon: Megaphone },
        { href: "/administradora/pqrs", label: "PQRS", icon: ChatCircleText },
        { href: "/administradora/reservas", label: "Reservas", icon: CalendarBlank },
      ],
    },
    {
      grupo: "Acceso",
      items: [
        { href: "/administradora/vehiculos", label: "Vehículos", icon: Car },
        { href: "/administradora/porteria", label: "Portería", icon: ShieldCheck },
      ],
    },
    {
      grupo: "Conjunto",
      items: [
        { href: "/administradora/estructura", label: "Estructura", icon: Buildings },
        { href: "/administradora/reglas", label: "Reglas", icon: Scales },
        { href: "/administradora/informes/asamblea", label: "Informe de asamblea", icon: FileText },
      ],
    },
  ];
}

function Marca({ variante }: { variante: Variante }) {
  return (
    <span className="flex items-center gap-3">
      <span aria-hidden className={cx("flex size-8 items-center justify-center rounded-md font-display text-md font-bold", estilo[variante].marca)}>
        R
      </span>
      <span className="font-display text-lg font-bold">Rexi</span>
    </span>
  );
}

function Lateral({ variante, actual }: { variante: Variante; actual: string }) {
  const e = estilo[variante];
  return (
    <div data-surface={variante === "b" ? "dark" : undefined} className="flex flex-1 flex-col gap-6 px-4 py-6">
      <div className="px-2">
        <Marca variante={variante} />
      </div>
      <nav aria-label="Administradora" className="flex flex-col gap-6">
        {navAdministradora(variante).map((g, i) => (
          <div key={g.grupo ?? i} className="flex flex-col gap-1">
            {g.grupo && <p className={cx("px-3 pb-1 type-caption font-medium", e.lateralGrupo)}>{g.grupo}</p>}
            {g.items.map((n) => {
              const activo = n.href === actual;
              const Icono = n.icon;
              return (
                <Link
                  key={n.href}
                  href={n.href}
                  aria-current={activo ? "page" : undefined}
                  className={cx("flex min-h-10 items-center gap-3 rounded-md px-3 type-label", activo ? cx(e.lateralActivo, "font-semibold") : e.lateralItem)}
                >
                  <Icono size={20} weight={activo ? "fill" : "regular"} aria-hidden />
                  {n.label}
                </Link>
              );
            })}
          </div>
        ))}
      </nav>
    </div>
  );
}

/** Backoffice de la administradora: barra lateral fija en escritorio, menú en celular y tablet, barra superior con conjunto, búsqueda y cuenta. */
export function MarcoAdministradora({ variante, actual, ruta, children }: { variante: Variante; actual: string; ruta: string; children: ReactNode }) {
  const e = estilo[variante];
  return (
    <div className={cx("flex min-h-full flex-col", e.lienzo)}>
      <CambiarVariante variante={variante} ruta={ruta} />
      <div className="flex flex-1">
        <aside className={cx("sticky top-0 hidden h-dvh w-64 shrink-0 flex-col overflow-y-auto desktop:flex", e.lateral)}>
          <Lateral variante={variante} actual={actual} />
        </aside>
        <div className="flex min-w-0 flex-1 flex-col">
          <header className={cx("sticky top-0 z-(--z-sticky) flex min-h-16 items-center gap-3 px-page", e.barraSuperior)}>
            <MenuMovil claseLateral={e.lateral}>
              <Lateral variante={variante} actual={actual} />
            </MenuMovil>
            <button type="button" className="inline-flex min-h-target min-w-0 items-center gap-2 rounded-md px-2 type-label hover:bg-surface-hover">
              <Buildings size={20} aria-hidden className="shrink-0 text-text-secondary" />
              <span className="truncate">{NOMBRE_CONJUNTO}</span>
              <CaretUpDown size={16} aria-hidden className="shrink-0 text-text-tertiary" />
            </button>
            <label className="ml-auto hidden min-h-10 w-80 items-center gap-2 rounded-md border-2 border-transparent bg-surface-subtle px-3 has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-focus tablet:flex">
              <MagnifyingGlass size={20} aria-hidden className="text-text-tertiary" />
              <span className="sr-only">Buscar</span>
              <input type="search" placeholder="Buscar unidad, residente o placa" className="min-w-0 flex-1 bg-transparent type-body-sm outline-none placeholder:text-text-tertiary" />
            </label>
            <button type="button" className="ml-auto inline-flex size-target items-center justify-center rounded-md hover:bg-surface-hover tablet:ml-0">
              <Bell size={24} aria-hidden />
              <span className="sr-only">Notificaciones</span>
            </button>
            <span aria-label="Carolina Ruiz" role="img" className="flex size-9 shrink-0 items-center justify-center rounded-full bg-primary-tint type-label font-semibold text-primary">
              CR
            </span>
          </header>
          <main className="mx-auto flex w-full max-w-content flex-1 flex-col gap-6 px-page pt-6 pb-12 tablet:pt-8">{children}</main>
        </div>
      </div>
    </div>
  );
}

const navResidente = (v: Variante): Item[] => [
  { href: `/direccion/${v}/residente`, label: "Inicio", icon: House },
  { href: "/residente/mi-cuenta", label: "Mi cuenta", icon: Wallet },
  { href: "/residente/visitantes", label: "Visitantes", icon: QrCode },
  { href: "/residente/reservas", label: "Reservas", icon: CalendarBlank },
  { href: "/residente/hogar", label: "Más", icon: ListChecks },
];

/** App del residente: barra superior simple y menú inferior de cinco destinos. */
export function MarcoResidente({ variante, actual, ruta, children }: { variante: Variante; actual: string; ruta: string; children: ReactNode }) {
  const e = estilo[variante];
  return (
    <div className={cx("flex min-h-full flex-col", e.lienzo)}>
      <CambiarVariante variante={variante} ruta={ruta} />
      <header className={cx("sticky top-0 z-(--z-sticky)", e.barraSuperior)}>
        <div className="mx-auto flex min-h-16 max-w-residente items-center gap-3 px-page">
          <Marca variante={variante} />
          <span className="ml-auto truncate type-body-sm text-text-secondary">{NOMBRE_CONJUNTO}</span>
          <button type="button" className="inline-flex size-target items-center justify-center rounded-md hover:bg-surface-hover">
            <Bell size={24} aria-hidden />
            <span className="sr-only">Notificaciones</span>
          </button>
        </div>
      </header>
      <main className="mx-auto flex w-full max-w-residente flex-1 flex-col gap-6 px-page pt-6 pb-28">{children}</main>
      <nav aria-label="Residente" className="fixed inset-x-0 bottom-0 z-(--z-sticky) border-t-2 border-divider bg-surface">
        <ul className="mx-auto grid max-w-residente grid-cols-5">
          {navResidente(variante).map((n) => {
            const activo = n.href === actual;
            const Icono = n.icon;
            return (
              <li key={n.href}>
                <Link
                  href={n.href}
                  aria-current={activo ? "page" : undefined}
                  className={cx("flex min-h-16 flex-col items-center justify-center gap-1 type-caption", activo ? "font-semibold text-primary" : "text-text-secondary hover:text-text")}
                >
                  <Icono size={24} weight={activo ? "fill" : "regular"} aria-hidden />
                  {n.label}
                </Link>
              </li>
            );
          })}
        </ul>
      </nav>
    </div>
  );
}

/** Portería: pantalla de la caseta, sin navegación lateral; destinos grandes arriba y vigilante de turno. */
export function MarcoPorteria({ variante, ruta, children }: { variante: Variante; ruta: string; children: ReactNode }) {
  const e = estilo[variante];
  const destinos = [
    { href: `/direccion/${variante}/porteria`, label: "Buscar", icon: MagnifyingGlass, activo: true },
    { href: "/porteria/adentro", label: "En el conjunto", icon: UsersThree },
    { href: "/porteria/encomiendas", label: "Encomiendas", icon: Package },
    { href: "/porteria/bitacora", label: "Bitácora", icon: Clock },
  ];
  return (
    <div className={cx("flex min-h-full flex-col", e.porteria)}>
      <CambiarVariante variante={variante} ruta={ruta} />
      <header data-surface={variante === "b" ? "dark" : undefined} className={e.porteriaBarra}>
        <div className="mx-auto flex max-w-content flex-wrap items-center gap-x-6 gap-y-2 px-page py-3">
          <Marca variante={variante} />
          <nav aria-label="Portería" className="order-last -mx-2 flex w-full gap-1 overflow-x-auto tablet:order-none tablet:w-auto">
            {destinos.map((d) => {
              const Icono = d.icon;
              return (
                <Link
                  key={d.href}
                  href={d.href}
                  aria-current={d.activo ? "page" : undefined}
                  className={cx(
                    "inline-flex min-h-target shrink-0 items-center gap-2 rounded-md px-3 type-label",
                    d.activo ? "bg-primary-tint text-primary" : "opacity-80 hover:opacity-100",
                  )}
                >
                  <Icono size={20} weight={d.activo ? "fill" : "regular"} aria-hidden />
                  {d.label}
                </Link>
              );
            })}
          </nav>
          <p className="ml-auto flex items-center gap-3 type-body-sm">
            <span className="font-medium">{deTurno.nombre.split(" ").slice(0, 2).join(" ")}</span>
            <span aria-hidden className="h-4 w-0.5 bg-current opacity-30" />
            <span className="opacity-80">{NOMBRE_CONJUNTO}</span>
          </p>
        </div>
      </header>
      <main className="mx-auto flex w-full max-w-porteria flex-1 flex-col gap-6 px-page pt-8 pb-12">{children}</main>
    </div>
  );
}
