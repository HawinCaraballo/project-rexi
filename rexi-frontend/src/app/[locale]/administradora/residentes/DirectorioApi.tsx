"use client";

import { useState } from "react";
import { CheckCircle, Plus } from "@phosphor-icons/react";
import { BarraLista } from "@/components/ui/BarraLista";
import { Filtrar } from "@/components/ui/Filtrar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column, type Orden } from "@/components/ui/DataTable";
import { Field } from "@/components/ui/Field";
import { Pagination } from "@/components/ui/Pagination";
import { PageTitle } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { useResidents } from "@/modules/residential/hooks/useResidents";
import type { AccountFilter, AccountView, ResidentRelation, ResidentRow } from "@/modules/residential/residents";
import { textoCuenta, textoRol, type Cuenta } from "./datos";

const POR_PAGINA = 20;

/** Estado de la API ↔ estado del prototipo. */
export const aCuenta: Record<AccountView, Cuenta> = { active: "activo", invited: "invitado", expired: "vencido", noAccount: "sin-cuenta", retired: "retirado" };
export const aRol: Record<ResidentRelation, keyof typeof textoRol> = { owner: "propietario", tenant: "arrendatario" };

const filtroApi = { todas: "all", "sin-activar": "notActivated", "sin-cuenta": "noAccount", retirado: "retired" } as const satisfies Record<string, AccountFilter>;
type Filtro = keyof typeof filtroApi;

const columnas: Column<ResidentRow>[] = [
  { key: "nombre", header: "Nombre", mobile: "title", render: (r) => r.name, sortValue: (r) => r.name },
  { key: "cuenta", header: "Cuenta", mobile: "status", render: (r) => textoCuenta[aCuenta[r.account]] },
  { key: "unidad", header: "Unidad", render: (r) => r.unit, sortValue: (r) => r.unit },
  { key: "rol", header: "Rol", render: (r) => textoRol[aRol[r.relation]] },
  { key: "documento", header: "Documento", mobile: "hidden", render: (r) => r.document },
];

/** A3 Directorio contra la API (CU-1.06.01). */
export function DirectorioApi({ enviada, cambio, sinCorreo }: { enviada?: string; cambio?: string; sinCorreo?: boolean }) {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const activo = listo ? complexId : null;
  const [busqueda, setBusqueda] = useState("");
  const [filtro, setFiltro] = useState<Filtro>("todas");
  const [pag, setPag] = useState(1);
  const [orden, setOrden] = useState<Orden>({ key: "nombre", dir: "asc" });

  const q = busqueda.trim();
  const lista = useResidents(activo, {
    q: q || undefined,
    account: filtroApi[filtro],
    sort: orden.key === "unidad" ? "unit" : "name",
    desc: orden.dir === "desc",
    page: pag,
    pageSize: POR_PAGINA,
  });
  const filas = lista.data?.items ?? [];
  const total = lista.data?.totalCount ?? 0;
  const filtrando = Boolean(q) || filtro !== "todas";
  // Sin residentes del todo: ni buscador ni filtro, solo el estado vacío con su acción.
  const vacio = !filtrando && lista.isSuccess && total === 0;

  const nuevo = (
    <ButtonLink href="/administradora/residentes/nuevo" icon={Plus} block>
      Nuevo propietario
    </ButtonLink>
  );
  const limpiar = () => {
    setBusqueda("");
    setFiltro("todas");
    setPag(1);
  };

  return (
    <>
      <PageTitle title="Residentes" description="Propietarios y arrendatarios de cada unidad, con el estado de su cuenta." aside={!vacio && !lista.isError ? nuevo : undefined} />
      {enviada && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          Invitación enviada. El enlace vence en 7 días.
        </p>
      )}
      {cambio && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          Propietario de {cambio} cambiado. {sinCorreo ? "Queda sin cuenta." : "La invitación va en camino."}
        </p>
      )}
      {lista.isError ? (
        <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void lista.refetch()}>Reintentar</Button>}>
          No se pudo cargar el directorio. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <div className="flex flex-col gap-4">
          {!vacio && (
            <BarraLista
              filtro={
                <Filtrar
                  grupos={[
                    {
                      label: "Cuenta",
                      options: [
                        { value: "todas", label: "Todas" },
                        { value: "sin-activar", label: "Sin activar" },
                        { value: "sin-cuenta", label: "Sin cuenta" },
                        { value: "retirado", label: "Retirados" },
                      ],
                      value: filtro,
                      porDefecto: "todas",
                      onChange: (v) => {
                        setFiltro(v as Filtro);
                        setPag(1);
                      },
                    },
                  ]}
                />
              }
            >
              <Field
                label="Buscar"
                type="search"
                placeholder="Nombre, unidad o documento"
                className="tablet:max-w-reading"
                value={busqueda}
                onChange={(e) => {
                  setBusqueda(e.target.value);
                  setPag(1);
                }}
              />
            </BarraLista>
          )}
          <DataTable
            caption="Residentes"
            columns={columnas}
            sort={orden}
            onSort={(o) => {
              setOrden(o);
              setPag(1);
            }}
            rows={filas}
            loading={lista.isPending}
            rowKey={(r) => r.id}
            rowHref={(r) => `/administradora/residentes/ficha?id=${r.id}`}
            actions={(r) => (
              <ButtonLink href={`/administradora/residentes/ficha?id=${r.id}`} size="sm" variant="ghost">
                Ver <span className="sr-only">a {r.name}</span>
              </ButtonLink>
            )}
            empty={
              filtrando ? (
                <EmptyState
                  title="Nadie coincide con la búsqueda"
                  description="Prueba con otro nombre, unidad o documento."
                  action={<Button variant="secondary" onClick={limpiar}>Limpiar la búsqueda</Button>}
                />
              ) : (
                <EmptyState title="Aún no hay residentes" description="Agrega a los propietarios para invitarlos a activar su cuenta." action={nuevo} />
              )
            }
          />
          <Pagination page={pag} pageSize={POR_PAGINA} total={lista.isPending ? 0 : total} onChange={setPag} label="Páginas de residentes" />
        </div>
      )}
    </>
  );
}
