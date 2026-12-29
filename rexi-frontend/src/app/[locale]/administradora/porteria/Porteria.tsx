"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { TiempoAgotado } from "@/components/ui/Estados";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tabs } from "@/components/ui/Tabs";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { USE_DEMO_DATA } from "@/lib/constants";
import { ListaUsuarios } from "@/modules/staff/components/ListaUsuarios";
import { turnos, vigilantePorId, type Turno } from "./datos";

type Vista = "vigilantes" | "turnos";

const POR_PAGINA = 20;

const cuando = (iso: string) => `${fechaCorta(iso)}, ${horaCorta(iso)}`;

const columnasTurnos: Column<Turno>[] = [
  { key: "vigilante", header: "Vigilante", mobile: "title", render: (t) => vigilantePorId(t.vigilanteId)?.nombre },
  {
    key: "cierre",
    header: "Estado",
    mobile: "status",
    render: (t) => (!t.cerro ? "Abierto ahora" : t.cierre === "cambio_de_usuario" ? "Cerrado por cambio de usuario" : "Cerrado por el vigilante"),
  },
  { key: "abrio", header: "Abrió", render: (t) => cuando(t.abrio) },
  { key: "cerro", header: "Cerró", render: (t) => (t.cerro ? cuando(t.cerro) : null) },
];

/** Los vigilantes son usuarios del conjunto: la misma lista de A8 Usuarios, con solo los de portería. */
export function Porteria({ estado }: { estado: string }) {
  const [vista, setVista] = useState<Vista>("vigilantes");
  const [aviso, setAviso] = useState("");
  const [conflicto, setConflicto] = useState(estado === "normal");
  const [pagTurnos, setPagTurnos] = useState(1);

  // Los turnos y el aviso de la caseta sin conexión aún son de la demo (CU-1.09.10): con la API no se muestran datos inventados.
  if (!USE_DEMO_DATA) return <ListaUsuarios rol="guard" />;

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/porteria" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar portería.
      </Banner>
    );

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/administradora/porteria" />;

  return (
    <>
      <p role="status" className="flex items-start gap-2 type-body empty:hidden">
        {aviso && (
          <>
            <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
            {aviso}
          </>
        )}
      </p>
      {conflicto && (
        <Banner
          tone="warning"
          action={
            <Button size="sm" variant="secondary" onClick={() => {
              setConflicto(false);
              setAviso("Registro revisado. Sigue en la bitácora.");
            }}>
              Marcar revisado
            </Button>
          }
        >
          Al volver la conexión, un registro quedó para revisar. A las 7:12 entró Pedro Gómez con un QR que el residente de A-302 había cancelado mientras la caseta estaba sin internet.
        </Banner>
      )}
      <Tabs
        label="Vista"
        options={[
          { value: "vigilantes", label: "Vigilantes" },
          { value: "turnos", label: "Turnos" },
        ]}
        value={vista}
        onChange={(v) => setVista(v as Vista)}
      >
        {vista === "vigilantes" ? (
          <ListaUsuarios rol="guard" estado={estado} />
        ) : (
          <div className="flex flex-col gap-4">
            <DataTable
              caption="Turnos de portería"
              columns={columnasTurnos}
              rows={pagina(estado === "vacio" ? [] : turnos, pagTurnos, POR_PAGINA)}
              rowKey={(t) => t.id}
              loading={estado === "cargando"}
              empty={<EmptyState title="Aún no hay turnos" description="Cuando un vigilante ingrese en la caseta, su turno aparece aquí." />}
            />
            <Pagination page={pagTurnos} pageSize={POR_PAGINA} total={estado === "normal" ? turnos.length : 0} onChange={setPagTurnos} label="Páginas de turnos" />
          </div>
        )}
      </Tabs>
    </>
  );
}
