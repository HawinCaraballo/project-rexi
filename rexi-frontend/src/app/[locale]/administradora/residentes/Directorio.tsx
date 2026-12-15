"use client";

import { BarraLista } from "@/components/ui/BarraLista";
import { Filtrar } from "@/components/ui/Filtrar";
import { useState } from "react";
import { CheckCircle, Plus } from "@phosphor-icons/react";
import type { Residente } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, ordenar, type Column, type Orden } from "@/components/ui/DataTable";
import { Field } from "@/components/ui/Field";
import { TiempoAgotado } from "@/components/ui/Estados";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { PageTitle } from "@/app/_wireframes/Shell";
import { USE_DEMO_DATA } from "@/lib/constants";
import { cuentaDe, directorio, textoCuenta, textoRol, type Cuenta } from "./datos";
import { DirectorioApi } from "./DirectorioApi";

const POR_PAGINA = 20;

type Filtro = "todas" | "sin-activar" | "sin-cuenta" | "retirado";

const filtros: Record<Filtro, (c: Cuenta) => boolean> = {
  todas: () => true,
  "sin-activar": (c) => c === "invitado" || c === "vencido",
  "sin-cuenta": (c) => c === "sin-cuenta",
  retirado: (c) => c === "retirado",
};

const columnas: Column<Residente>[] = [
  { key: "nombre", header: "Nombre", mobile: "title", render: (r) => r.nombre, sortValue: (r) => r.nombre },
  {
    key: "cuenta",
    header: "Cuenta",
    mobile: "status",
    render: (r) => {
      const c = cuentaDe(r);
      return textoCuenta[c];
    },
  },
  { key: "unidad", header: "Unidad", render: (r) => r.unidadId, sortValue: (r) => r.unidadId },
  { key: "rol", header: "Rol", render: (r) => textoRol[r.rol] },
  { key: "documento", header: "Documento", mobile: "hidden", render: (r) => r.documento },
];

const normal = (t: string) => t.toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "");

type Props = { estado: string; enviada?: string; cambio?: string; sinCorreo?: boolean };

export function Directorio(props: Props) {
  return USE_DEMO_DATA ? <DirectorioDemo {...props} /> : <DirectorioApi enviada={props.enviada} cambio={props.cambio} sinCorreo={props.sinCorreo} />;
}

function DirectorioDemo({ estado, enviada, cambio, sinCorreo }: Props) {
  const [busqueda, setBusqueda] = useState("");
  const [filtro, setFiltro] = useState<Filtro>("todas");
  const [pag, setPag] = useState(1);
  const [orden, setOrden] = useState<Orden>({ key: "nombre", dir: "asc" });

  const base = estado === "vacio" ? [] : directorio;
  const q = normal(busqueda.trim());
  const filas = ordenar(
    base.filter((r) => filtros[filtro](cuentaDe(r)) && (!q || normal(`${r.nombre} ${r.unidadId} ${r.documento}`).includes(q))),
    columnas,
    orden,
  );
  const filtrando = Boolean(q) || filtro !== "todas";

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
      <PageTitle title="Residentes" description="Propietarios y arrendatarios de cada unidad, con el estado de su cuenta." aside={base.length > 0 && estado !== "error" && estado !== "tiempo-agotado" ? nuevo : undefined} />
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
      {estado === "tiempo-agotado" ? (
        <TiempoAgotado reintentar="/administradora/residentes" />
      ) : estado === "error" ? (
        <Banner tone="error" action={<ButtonLink href="/administradora/residentes" size="sm" variant="secondary">Reintentar</ButtonLink>}>
          No se pudo cargar el directorio. Revisa la conexión e intenta de nuevo.
        </Banner>
      ) : (
        <div className="flex flex-col gap-4">
          {base.length > 0 && (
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
                      setFiltro(v as typeof filtro);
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
            rows={pagina(filas, pag, POR_PAGINA)}
            loading={estado === "cargando"}
            rowKey={(r) => r.id}
            rowHref={(r) => `/administradora/residentes/ficha?id=${r.id}`}
            actions={(r) => (
              <ButtonLink href={`/administradora/residentes/ficha?id=${r.id}`} size="sm" variant="ghost">
                Ver <span className="sr-only">a {r.nombre}</span>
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
          <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={setPag} label="Páginas de residentes" />
        </div>
      )}
    </>
  );
}
