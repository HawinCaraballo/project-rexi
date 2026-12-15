"use client";

import { BarraLista } from "@/components/ui/BarraLista";
import { Filtrar } from "@/components/ui/Filtrar";
import { useMemo, useState } from "react";
import { Plus, QrCode } from "@phosphor-icons/react";
import { estadoQR, type Visita } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { SinAccesoRol, viveAhi, type Rol } from "../rol";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { horaCorta } from "@/lib/fechas";
import { useDemo } from "@/lib/demo/store";
import { grupo, misVisitasDe, textoEstado, vigencia, type Grupo } from "./visitas";
import { USE_DEMO_DATA } from "@/lib/constants";
import { MisVisitantesApi } from "./MisVisitantesApi";

export const filtros: { value: Grupo; label: string }[] = [
  { value: "proximos", label: "Próximos" },
  { value: "adentro", label: "Adentro" },
  { value: "frecuentes", label: "Frecuentes" },
  { value: "vencidos", label: "Vencidos" },
];

const columns: Column<Visita>[] = [
  { key: "nombre", header: "Visitante", mobile: "title", render: (v) => v.nombreVisitante },
  {
    key: "estado",
    header: "Estado",
    mobile: "status",
    render: (v) => {
      const e = estadoQR(v);
      if (v.entrada && !v.salida) return e === "vencido" ? "Vencida, sigue adentro" : `Adentro desde ${horaCorta(v.entrada)}`;
      return textoEstado[e];
    },
  },
  { key: "vigencia", header: "Vigencia", render: vigencia },
  { key: "placa", header: "Vehículo", render: (v) => v.placa ?? "A pie" },
];

export function MisVisitantes(props: { estado: string; rol: Rol }) {
  return USE_DEMO_DATA ? <MisVisitantesDemo {...props} /> : <MisVisitantesApi />;
}

function MisVisitantesDemo({ estado, rol }: { estado: string; rol: Rol }) {
  const [filtro, setFiltro] = useState<Grupo>("proximos");
  // Las visitas del almacén de la demo: las que crea el residente y las que portería marca adentro o afuera.
  const demo = useDemo();
  const misVisitas = useMemo(() => misVisitasDe(demo.visitas), [demo.visitas]);
  const filas = estado === "vacio" ? [] : misVisitas.filter((v) => grupo(v) === filtro);

  if (estado === "error")
    return <Banner tone="error" action={<ButtonLink href="/residente/visitantes" size="sm" variant="secondary">Reintentar</ButtonLink>}>No pudimos cargar tus visitantes. Revisa tu conexión e intenta de nuevo.</Banner>;
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/residente/visitantes" />;
  // E6: el propietario que no vive en la unidad no registra visitantes (F6).
  if (!viveAhi(rol)) return <SinAccesoRol titulo="Solo quien vive en la unidad registra visitantes" />;
  const offline = estado === "sin-conexion";

  return (
    <>
      {offline && <SinConexion />}
      {/* La acción principal y «Filtrar» en la misma línea, arriba de la lista. */}
      <BarraLista alinear="centro" filtro={<Filtrar grupos={[{ label: "Mostrar", options: filtros, value: filtro, onChange: (v) => setFiltro(v as Grupo), porDefecto: "proximos" }]} />}>
        {offline ? (
          <Button icon={Plus} disabled block>
            Registrar visitante
          </Button>
        ) : (
          <ButtonLink href="/residente/visitantes/nuevo" icon={Plus} block>
            Registrar visitante
          </ButtonLink>
        )}
      </BarraLista>
      <DataTable pageSize={20} layout="cards"
        caption="Mis visitantes"
        columns={columns}
        rows={filas}
        loading={estado === "cargando"}
        rowKey={(v) => v.id}
        actions={(v) =>
          grupo(v) === "vencidos" ? null : (
            <ButtonLink href={`/residente/visitantes/${v.id}`} size="sm" variant="ghost" icon={QrCode}>
              Ver QR <span className="sr-only">de {v.nombreVisitante}</span>
            </ButtonLink>
          )
        }
        empty={
          <EmptyState
            title={estado === "vacio" ? "Aún no tienes visitantes" : "No hay visitantes en este filtro"}
            description={estado === "vacio" ? "Registra a quien te visita y compártele el QR para entrar sin esperar." : "Cambia el filtro para ver tus otros visitantes."}
          />
        }
      />
    </>
  );
}
