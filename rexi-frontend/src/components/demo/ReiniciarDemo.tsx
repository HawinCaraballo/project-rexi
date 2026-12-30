"use client";

import { useState } from "react";
import { ArrowCounterClockwise } from "@phosphor-icons/react";
import { Button } from "@/components/ui/Button";
import { Dialog } from "@/components/ui/Dialog";
import { reiniciarDemo } from "@/lib/demo/store";
import { useComplexStore } from "@/store/complexStore";

/** Vuelve la demo a los datos de ejemplo. Pide confirmación porque borra lo que se hizo en este navegador. */
export function ReiniciarDemo() {
  const [abierto, setAbierto] = useState(false);
  const [listo, setListo] = useState(false);

  return (
    <div className="flex flex-col items-start gap-2">
      <Button variant="secondary" icon={ArrowCounterClockwise} onClick={() => setAbierto(true)}>
        Reiniciar demo
      </Button>
      <p role="status" className="type-caption text-text-secondary">
        {listo ? "Listo: la demo volvió a los datos de ejemplo." : ""}
      </p>
      <Dialog
        open={abierto}
        onOpenChange={setAbierto}
        title="¿Reiniciar la demo?"
        description="Se borra lo que se registró en este navegador: vehículos, visitas, pagos y encomiendas vuelven a los datos de ejemplo."
        footer={
          <>
            <Button
              onClick={() => {
                reiniciarDemo();
                useComplexStore.getState().setActiveComplex(null);
                setAbierto(false);
                setListo(true);
              }}
            >
              Reiniciar
            </Button>
            <Button variant="ghost" onClick={() => setAbierto(false)}>
              Cancelar
            </Button>
          </>
        }
      />
    </div>
  );
}
