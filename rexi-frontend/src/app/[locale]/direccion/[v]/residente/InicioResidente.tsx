"use client";

import { Estado } from "@/components/ui/Estado";
import { useState } from "react";
import { Link } from "@/i18n/navigation";
import { ArrowRight, CalendarBlank, CaretRight, ChatCircleText, Eye, EyeSlash, Package, PushPin, QrCode, Receipt } from "@phosphor-icons/react";
import { resumenCuenta } from "@/data";
import { cx, formatCOP } from "@/lib/format";
import { fechaCorta } from "@/lib/fechas";
import { Button } from "@/components/ui/Button";
import { primerNombre } from "../../../administradora/residentes/datos";
import { comunicadosPara, esImportante } from "../../../administradora/comunicados/datos";
import { codigoDe, encomiendasIniciales, porEntregar, textoTipo } from "../../../porteria/encomiendas/datos";
import { HOY, activa, fechaDia, reservasIniciales, textoBloque, zonaPorId } from "../../../residente/reservas/datos";
import { hogarDe } from "../../../residente/hogar/hogar";
import { estilo, type Variante } from "../../_marco/variantes";

const accesos = [
  { href: "/residente/visitantes/nuevo", label: "Invitar visitante", icon: QrCode },
  { href: "/residente/mi-cuenta", label: "Reportar pago", icon: Receipt },
  { href: "/residente/reservas/nueva", label: "Reservar zona", icon: CalendarBlank },
  { href: "/residente/pqrs/nueva", label: "Crear PQRS", icon: ChatCircleText },
];

export function InicioResidente({ variante }: { variante: Variante }) {
  const e = estilo[variante];
  const h = hogarDe("vive");
  const r = resumenCuenta(h.unidad);
  const [verCodigo, setVerCodigo] = useState(false);
  const fijo = comunicadosPara(h.yo.id).find(esImportante);
  const paquetes = porEntregar(encomiendasIniciales).filter((p) => p.unidadId === h.unidad);
  const reserva = reservasIniciales.filter((x) => x.unidadId === h.unidad && activa(x) && x.dia >= HOY).toSorted((a, b) => a.dia.localeCompare(b.dia))[0];
  const alDia = r.saldoPendiente === 0;

  return (
    <>
      <div className="flex flex-col gap-1">
        <h1 className="type-title-1">Hola, {primerNombre(h.yo.nombre)}</h1>
        <p className="type-body text-text-secondary">Unidad {h.unidad}</p>
      </div>

      {/* Estado de la cuota: lo primero que busca el residente */}
      <section data-surface={variante === "b" ? "dark" : undefined} aria-labelledby="t-cuota" className={cx("flex flex-col gap-4 p-card", e.heroResidente)}>
        <h2 id="t-cuota" className={cx("type-label", e.heroSecundario)}>
          Mi cuota de Diciembre
        </h2>
        <p className="type-display tabular-nums">{alDia ? "Al día" : formatCOP(r.saldoPendiente)}</p>
        <p className={cx("type-body-sm", e.heroSecundario)}>{alDia ? "Pagaste Diciembre. La próxima cuota llega el 1 de Enero." : "Por pagar antes del 15 de Diciembre."}</p>
        <Link
          href="/residente/mi-cuenta"
          className={cx(
            "inline-flex min-h-target items-center gap-2 self-start rounded-md px-4 type-label",
            variante === "b" ? "bg-surface text-primary hover:bg-primary-tint" : "border-2 border-primary text-primary hover:bg-primary-tint",
          )}
        >
          Ver mi cuenta
          <ArrowRight size={16} aria-hidden />
        </Link>
      </section>

      {/* Accesos rápidos */}
      <nav aria-label="Accesos rápidos" className="grid grid-cols-2 gap-3 tablet:grid-cols-4">
        {accesos.map((a) => {
          const Icono = a.icon;
          return (
            <Link key={a.href} href={a.href} className={cx("flex min-h-24 flex-col justify-between gap-3 p-4 hover:bg-surface-hover active:bg-primary-tint", e.tarjeta)}>
              <Icono size={28} aria-hidden className={variante === "b" ? "text-secondary" : "text-primary"} />
              <span className="type-label">{a.label}</span>
            </Link>
          );
        })}
      </nav>

      {fijo && (
        <Link href={`/residente/comunicados/detalle?id=${fijo.id}`} className="group flex items-start gap-3 rounded-lg bg-primary-tint p-card text-primary active:bg-primary-tint/80">
          <PushPin size={24} weight="fill" aria-hidden className="mt-0.5 shrink-0" />
          <span className="flex min-w-0 flex-1 flex-col gap-1">
            <span className="type-label group-hover:underline">{fijo.titulo}</span>
            <span className="line-clamp-2 type-body-sm">{fijo.texto}</span>
          </span>
          <CaretRight size={20} aria-hidden className="mt-0.5 shrink-0" />
        </Link>
      )}

      {paquetes.length > 0 && (
        <section aria-labelledby="t-encomiendas" className={cx("flex flex-col gap-4 p-card", e.tarjeta)}>
          <div className="flex items-center gap-3">
            <Package size={24} aria-hidden className="shrink-0 text-text-secondary" />
            <h2 id="t-encomiendas" className="type-title-3">
              {paquetes.length === 1 ? "Tienes 1 encomienda" : `Tienes ${paquetes.length} encomiendas`} en portería
            </h2>
          </div>
          <ul className="flex flex-col gap-1 type-body text-text-secondary">
            {paquetes.map((p) => (
              <li key={p.id}>
                {textoTipo[p.tipo]} de {p.remitente}
              </li>
            ))}
          </ul>
          <div className="flex flex-wrap items-center justify-between gap-4 rounded-md bg-surface-subtle p-4">
            <dl className="flex flex-col gap-1">
              <dt className="type-caption text-text-tertiary">Código de retiro</dt>
              <dd aria-live="polite" className="type-title-1 tabular-nums tracking-code">
                {verCodigo ? codigoDe(h.unidad) : <span aria-label="Oculto">••••</span>}
              </dd>
            </dl>
            <Button variant="secondary" size="sm" icon={verCodigo ? EyeSlash : Eye} aria-pressed={verCodigo} onClick={() => setVerCodigo((v) => !v)}>
              {verCodigo ? "Ocultar" : "Ver código"}
            </Button>
          </div>
        </section>
      )}

      {reserva && (
        <section aria-labelledby="t-reserva" className={cx("flex items-center gap-4 p-card", e.tarjeta)}>
          <CalendarBlank size={24} aria-hidden className="shrink-0 text-text-secondary" />
          <div className="flex min-w-0 flex-1 flex-col gap-1">
            <h2 id="t-reserva" className="type-label">
              {zonaPorId(reserva.zonaId)!.nombre}, {fechaDia(reserva.dia)}
            </h2>
            <p className="flex flex-wrap items-center gap-x-3 gap-y-1 type-body-sm text-text-secondary">
              {textoBloque(zonaPorId(reserva.zonaId)!, reserva.hora)}
              <Estado>{reserva.estado === "pendiente" ? "Por aprobar" : "Confirmada"}</Estado>
            </p>
          </div>
          <Link href="/residente/reservas" className="inline-flex size-target shrink-0 items-center justify-center rounded-md hover:bg-surface-hover">
            <CaretRight size={20} aria-hidden />
            <span className="sr-only">Ver mis reservas</span>
          </Link>
        </section>
      )}
      <p className="sr-only">Actualizado el {fechaCorta(HOY)}</p>
    </>
  );
}
