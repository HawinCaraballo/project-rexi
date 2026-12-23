"use client";

import type { ReactNode } from "react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Datum } from "@/app/_wireframes/Shell";
import type { Cuota } from "@/data";
import { formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import type { AccountFee } from "../types";

/** Una cuota con lo que falta pagar: la forma que comparten la demo y la API. */
export interface CuotaConSaldo {
  cuota: Cuota;
  pendiente: number;
}

/** La cuota de la API con la forma que usa el detalle de la demo. */
export function cuotaDeApi(f: AccountFee): CuotaConSaldo {
  return {
    cuota: {
      id: f.id,
      unidadId: "",
      periodo: f.period as Cuota["periodo"],
      fechaLimite: f.dueDate as Cuota["fechaLimite"],
      valorBase: f.base,
      valorParqueadero: f.parking,
      valorDeposito: f.storage,
      valorExtraordinaria: f.extraordinary,
      extraordinarias: f.extraordinaryItems?.map((e) => ({ nombre: e.name, valor: e.amount })),
      multas: f.fineItems?.map((m) => ({ falta: m.offense, valor: m.amount })),
      valorMultas: f.fine ?? 0,
      zonasComunes: f.zoneFeeItems?.map((z) => ({ zona: z.zone, fecha: z.date, valor: z.amount })),
      valorZonasComunes: f.zoneFee ?? 0,
      interesMora: f.lateInterest,
      saldoAFavorAplicado: f.creditApplied,
      total: f.total,
      estado: "enviada",
      generadaEl: "",
    },
    pendiente: f.pending,
  };
}

function partesDe(c: Cuota) {
  return [
    { label: "Administración", valor: c.valorBase },
    { label: "Parqueadero", valor: c.valorParqueadero },
    { label: "Depósito", valor: c.valorDeposito },
    // Con nombres, una línea por extraordinaria («Extraordinaria: Fachada»); sin ellos, la suma.
    ...(c.extraordinarias?.length ? c.extraordinarias.map((e) => ({ label: `Extraordinaria: ${e.nombre}`, valor: e.valor })) : [{ label: "Extraordinaria", valor: c.valorExtraordinaria }]),
    // Multas firmes: una línea por multa («Multa: Ruido»); sin detalle, la suma.
    ...(c.multas?.length ? c.multas.map((m) => ({ label: `Multa: ${m.falta}`, valor: m.valor })) : [{ label: "Multas", valor: c.valorMultas ?? 0 }]),
    // Canon de zonas comunes: una línea por reserva («Zonas comunes: Salón social»); sin detalle, la suma.
    ...(c.zonasComunes?.length ? c.zonasComunes.map((z) => ({ label: `Zonas comunes: ${z.zona}`, valor: z.valor })) : [{ label: "Zonas comunes", valor: c.valorZonasComunes ?? 0 }]),
    { label: "Interés de mora", valor: c.interesMora },
    { label: "Saldo a favor", valor: -c.saldoAFavorAplicado },
  ].filter((x) => x.valor !== 0);
}

/** De qué se compone una cuota. Lo usan Mi cuenta (C2) y Estado de cuenta (A5); `accion` es el botón propio de cada pantalla. */
export function DetalleCuota({ fila, accion, error, onClose }: { fila: CuotaConSaldo | null; accion?: ReactNode; error?: string | null; onClose: () => void }) {
  const c = fila?.cuota;
  return (
    <Dialog
      open={fila !== null}
      onOpenChange={(o) => !o && onClose()}
      title={c ? `Cuota de ${nombrePeriodo(c.periodo).toLowerCase()}` : ""}
      description={c ? `Vence el ${fechaCorta(c.fechaLimite)}` : undefined}
      footer={
        <>
          {accion}
          <DialogClose asChild>
            <Button variant="ghost">Cerrar</Button>
          </DialogClose>
        </>
      }
    >
      {c && fila && (
        <div className="flex flex-col gap-4">
          {error && <Banner tone="error" live>{error}</Banner>}
          <dl className="grid grid-cols-2 gap-4">
            {/* Dos multas pueden tener la misma falta: la clave lleva la posición. */}
            {partesDe(c).map((x, i) => (
              <Datum key={`${i}-${x.label}`} label={x.label} numeric>
                {formatCOP(x.valor)}
              </Datum>
            ))}
            <Datum label="Total" numeric strong>
              {formatCOP(c.total)}
            </Datum>
            <Datum label="Pendiente" numeric strong>
              {formatCOP(fila.pendiente)}
            </Datum>
          </dl>
        </div>
      )}
    </Dialog>
  );
}
