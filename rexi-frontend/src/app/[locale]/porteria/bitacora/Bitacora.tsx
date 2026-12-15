"use client";

import { useState } from "react";
import { useRouter } from "@/i18n/navigation";
import { CloudArrowUp, WifiSlash } from "@phosphor-icons/react";
import { AHORA, visitasAdentro } from "@/data";
import { useDemo } from "@/lib/demo/store";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Select } from "@/components/ui/Field";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { horaCorta } from "@/lib/fechas";
import { Datum } from "@/app/_wireframes/Shell";
import { porEntregar } from "../encomiendas/datos";
import { porSincronizar, textoEvento, type Evento } from "./datos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { BitacoraApi } from "./BitacoraApi";

const POR_PAGINA = 20;

/** Franjas del turno para filtrar por hora (turno desde las 6:00). */
export const franjas = [
  { value: "todas", label: "Todo el turno", desde: 0, hasta: 24 },
  { value: "6-8", label: "6:00 a 8:00", desde: 6, hasta: 8 },
  { value: "8-10", label: "8:00 a 10:00", desde: 8, hasta: 10 },
  { value: "10", label: "Desde las 10:00", desde: 10, hasta: 24 },
];
export const horaDe = (iso: string) => Number(iso.slice(11, 13));

export const columnas: Column<Evento>[] = [
  { key: "quien", header: "Quién", mobile: "title", render: (e) => e.quien },
  {
    key: "tipo",
    header: "Qué pasó",
    mobile: "status",
    render: (e) => (
      <span className="inline-flex items-center gap-2">
        {textoEvento[e.tipo]}
        {e.porSincronizar && (
          <span className="inline-flex items-center gap-1 type-caption text-text-secondary">
            <CloudArrowUp size={16} aria-hidden />
            Por sincronizar
          </span>
        )}
        {e.sinConexion && (
          <span className="inline-flex items-center gap-1 type-caption text-text-secondary">
            <WifiSlash size={16} aria-hidden />
            Sin conexión
          </span>
        )}
      </span>
    ),
  },
  { key: "hora", header: "Hora", render: (e) => horaCorta(e.hora) },
  { key: "unidad", header: "Unidad", render: (e) => e.unidad },
  { key: "nota", header: "Nota", render: (e) => e.nota },
];

export function Bitacora({ estado }: { estado: string }) {
  return USE_DEMO_DATA ? <BitacoraDemo estado={estado} /> : <BitacoraApi />;
}

function BitacoraDemo({ estado }: { estado: string }) {
  const router = useRouter();
  const [pag, setPag] = useState(1);
  const [cerrando, setCerrando] = useState(false);
  const [trabajando, setTrabajando] = useState(false);
  const [franja, setFranja] = useState("todas");
  const [tipo, setTipo] = useState<"todos" | Evento["tipo"]>("todos");
  const offline = estado === "sin-conexion";
  const f = franjas.find((x) => x.value === franja)!;
  // La bitácora vive en el almacén de la demo: lo que registra Buscar o En el conjunto aparece aquí.
  const demo = useDemo();
  const bitacora = demo.eventos;
  const filas = (estado === "vacio" ? [] : offline ? [...porSincronizar, ...bitacora] : bitacora).filter(
    (e) => horaDe(e.hora) >= f.desde && horaDe(e.hora) < f.hasta && (tipo === "todos" || e.tipo === tipo),
  );
  const adentro = visitasAdentro(AHORA, demo.visitas);
  const vencidas = adentro.filter((f) => f.vencida).length;

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/porteria/bitacora" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar la bitácora. Lo registrado está guardado.
      </Banner>
    );
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/porteria/bitacora" />;

  return (
    <>
      {offline && <SinConexion pendientes={porSincronizar.length} />}
      <div className="flex flex-col gap-4">
        {/* Filtros de las columnas Hora y Qué pasó, en una sola fila a la izquierda. */}
        <div className="flex flex-wrap gap-4">
          <Select label="Hora" value={franja} onChange={(e) => { setFranja(e.target.value); setPag(1); }} className="w-full tablet:max-w-filter">
            {franjas.map((x) => (
              <option key={x.value} value={x.value}>
                {x.label}
              </option>
            ))}
          </Select>
          <Select label="Qué pasó" value={tipo} onChange={(e) => { setTipo(e.target.value as typeof tipo); setPag(1); }} className="w-full tablet:max-w-filter">
            <option value="todos">Todo</option>
            {(Object.keys(textoEvento) as Evento["tipo"][]).map((t) => (
              <option key={t} value={t}>
                {textoEvento[t]}
              </option>
            ))}
          </Select>
        </div>
        <DataTable
          caption="Registros del turno"
          columns={columnas}
          rows={pagina(filas, pag, POR_PAGINA)}
          rowKey={(e) => e.id}
          loading={estado === "cargando"}
          empty={
            estado !== "vacio" && (franja !== "todas" || tipo !== "todos") ? (
              <EmptyState title="Nada con esos filtros" />
            ) : (
              <EmptyState title="Aún no hay registros en tu turno" description="Cada entrada, salida o entrada negada queda aquí a tu nombre." />
            )
          }
        />
        <Pagination page={pag} pageSize={POR_PAGINA} total={estado === "cargando" ? 0 : filas.length} onChange={setPag} label="Páginas de la bitácora" />
      </div>
      <ActionBar note="Al cerrar, el que entra ve el resumen.">
        <Button onClick={() => setCerrando(true)}>Cerrar turno</Button>
      </ActionBar>

      <Dialog
        open={cerrando}
        onOpenChange={setCerrando}
        title="¿Cerrar tu turno?"
        description="Este es el resumen que recibe el que entra."
        footer={
          <>
            <Button loading={trabajando} onClick={() => {
              setTrabajando(true);
              setTimeout(() => router.push("/porteria/ingreso?cerrado=1"), 800);
            }}>
              Cerrar turno
            </Button>
            <Button variant="ghost" onClick={() => setCerrando(false)}>
              Seguir en el turno
            </Button>
          </>
        }
      >
        <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-3">
          <Datum label="Visitantes adentro" strong numeric>{adentro.length}</Datum>
          <Datum label="Visitas vencidas" strong numeric>{vencidas}</Datum>
          <Datum label="Encomiendas por entregar" strong numeric>{porEntregar(demo.encomiendas).length}</Datum>
        </dl>
        <p className="type-body-sm text-text-secondary">Si la caseta está sin conexión, lo registrado queda en este equipo y se sincroniza al volver internet.</p>
      </Dialog>
    </>
  );
}
