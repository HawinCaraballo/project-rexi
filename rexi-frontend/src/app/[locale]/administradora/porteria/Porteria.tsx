"use client";

import { useState } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { TiempoAgotado } from "@/components/ui/Estados";
import { Tabs } from "@/components/ui/Tabs";
import { USE_DEMO_DATA } from "@/lib/constants";
import { ListaTurnos } from "@/modules/gate/components/ListaTurnos";
import { ListaUsuarios } from "@/modules/staff/components/ListaUsuarios";

type Vista = "vigilantes" | "turnos";

/** Los vigilantes son usuarios del conjunto: la misma lista de A8 Usuarios, con solo los de portería. */
export function Porteria({ estado }: { estado: string }) {
  const [vista, setVista] = useState<Vista>("vigilantes");
  const [aviso, setAviso] = useState("");
  // El aviso de la caseta sin conexión aún es de la demo (CU-1.09.12): con la API no se muestran datos inventados.
  const [conflicto, setConflicto] = useState(USE_DEMO_DATA && estado === "normal");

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
          <ListaTurnos estado={estado} />
        )}
      </Tabs>
    </>
  );
}
