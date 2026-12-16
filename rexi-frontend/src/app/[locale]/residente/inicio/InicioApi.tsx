"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, Buildings, CaretRight, CheckCircle, Circle, Eye, EyeSlash, Lock, PushPin } from "@phosphor-icons/react";
import { Link, useRouter } from "@/i18n/navigation";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Brillo, conBrillo } from "@/components/ui/Brillo";
import { Skeleton } from "@/components/ui/DataTable";
import { Select } from "@/components/ui/Field";
import { Chulo } from "@/components/ui/Movimiento";
import { PageTitle, Panel } from "@/app/_wireframes/Shell";
import { cx, formatCOP } from "@/lib/format";
import { fechaCorta, nombrePeriodo } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyAnnouncements } from "@/modules/announcements/hooks/useAnnouncements";
import { useMyAccount } from "@/modules/finance/hooks/useFees";
import { accesoDeRegla, cuotasVencidas, textoAvisoPrevio, textoBloqueo } from "@/modules/finance/mora";
import type { Account } from "@/modules/finance/types";
import { useMyParcels } from "@/modules/parcels/hooks/useParcels";
import { KIND_A_TIPO } from "@/modules/parcels/types";
import { homeService } from "@/modules/residential/services/homeService";
import { textoTipo } from "../../porteria/encomiendas/datos";
import { primerNombre, textoFinContrato } from "../../administradora/residentes/datos";
import { AVISO, GRACIA, diasHasta, sumarDias, type Paso } from "../hogar/hogar";
import { esImportanteApi } from "../../administradora/comunicados/ComunicadosApi";
import { accesos, pasos } from "./Inicio";

const aPaso: Record<"vehicle" | "family" | "tenant", Paso> = { vehicle: "vehiculo", family: "familia", tenant: "arrendatario" };

/** El mes siguiente a un periodo «yyyy-MM». */
function siguiente(periodo: string): string {
  const [y, m] = periodo.split("-").map(Number);
  return m === 12 ? `${y + 1}-01` : `${y}-${String(m + 1).padStart(2, "0")}`;
}

/** Texto de la tarjeta «Mi cuota» con los meses de la cuenta real (mismo texto del prototipo). */
function textoCuota(a: Account): string {
  const ultima = [...a.fees].sort((x, y) => y.period.localeCompare(x.period))[0];
  const mes = ultima ? nombrePeriodo(ultima.period) : "";
  switch (a.status) {
    case "paid":
      return ultima ? `Pagaste ${mes}. La próxima cuota llega el 1 de ${nombrePeriodo(siguiente(ultima.period))}.` : "Estás al día.";
    case "pending": {
      // La cuota por pagar más antigua.
      const debe = [...a.fees].filter((f) => f.pending > 0).sort((x, y) => x.period.localeCompare(y.period))[0];
      return `La cuota de ${debe ? nombrePeriodo(debe.period) : mes} está por pagar. Cuando pagues, reporta el comprobante aquí.`;
    }
    case "inValidation":
      return "Tu comprobante está en validación. Te avisamos cuando lo revisen.";
    case "overdue":
      return "Tienes cuotas vencidas. Ponte al día para evitar restricciones.";
  }
}

/** C1 Inicio del residente contra la API: cuota, accesos según su rol, fin del contrato y primeros pasos (CU-1.06.06). */
export function InicioApi({ nuevo, unidad }: { nuevo: boolean; unidad?: string }) {
  const listo = useRequireSession();
  const router = useRouter();
  const hogar = useQuery({ queryKey: ["my-home", unidad ?? null], queryFn: () => homeService.get(unidad), enabled: listo });
  const cuenta = useMyAccount(listo);
  // F8: el comunicado importante queda fijo arriba hasta la fecha que eligió la administradora.
  const fijos = (useMyAnnouncements(listo).data ?? []).filter(esImportanteApi);

  if (hogar.isError)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void hogar.refetch()}>Reintentar</Button>}>
        No se pudo cargar tu inicio. Revisa la conexión e intenta de nuevo.
      </Banner>
    );
  const h = hogar.data;
  if (!h)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-10 w-1/2 rounded-md" />
        <Skeleton className="h-40 w-full rounded-lg" />
      </div>
    );

  // La cuenta del residente es la de su primera unidad; con otra unidad elegida se muestra solo el enlace.
  const a = cuenta.data && cuenta.data.unitId === h.unitId ? cuenta.data : undefined;
  const mora = a?.arrears ?? null;
  const bloqueados = new Set((mora?.blocked ?? []).map((r) => accesoDeRegla[r]));
  const esPropietario = h.relation === "owner";
  const fin = esPropietario ? h.tenant?.contractEnd : h.contractEnd;
  const dias = fin ? diasHasta(fin) : Infinity;
  const misPasos = h.steps.map((s) => ({ paso: aPaso[s.step], hecho: s.done }));
  const listos = misPasos.filter((p) => p.hecho).length;

  return (
    <>
      <PageTitle
        title={`Hola, ${primerNombre(h.name)}`}
        description={
          <span className="inline-flex items-center gap-2">
            <Buildings size={20} aria-hidden />
            Unidad {h.unit}
          </span>
        }
        aside={
          h.units.length > 1 ? (
            <Select label="Unidad" value={h.unitId} onChange={(e) => router.push(`/residente/inicio?unidad=${e.target.value}`)} className="tablet:w-filter">
              {h.units.map((x) => (
                <option key={x.id} value={x.id}>
                  {x.label}
                </option>
              ))}
            </Select>
          ) : undefined
        }
      />

      {nuevo && (
        <p role="status" className="flex items-start gap-2 type-body">
          <Chulo size={24} className="text-secondary" />
          Tu cuenta está activa.
        </p>
      )}

      <section data-surface="dark" aria-labelledby="t-cuota" className={cx("flex flex-col gap-4 rounded-lg bg-primary p-card text-on-primary", conBrillo)}>
        <Brillo />
        <h2 id="t-cuota" className="type-label text-on-primary/80">
          Mi cuota
        </h2>
        {cuenta.isPending && listo ? (
          <div aria-busy="true" className="flex flex-col gap-2">
            <span className="sr-only">Cargando</span>
            <span className="h-10 w-1/2 animate-skeleton rounded-md bg-white/20" />
          </div>
        ) : a ? (
          <>
            <p className="type-display tabular-nums">{a.balanceDue > 0 ? formatCOP(a.balanceDue) : "Al día"}</p>
            <p className="type-body-sm text-on-primary">{textoCuota(a)}</p>
          </>
        ) : cuenta.isError ? (
          <p className="type-body-sm text-on-primary">No pudimos cargar tu cuota. Revisa tu conexión e intenta de nuevo.</p>
        ) : null}
        <ButtonLink href="/residente/mi-cuenta" variant="inverse" icon={ArrowRight} className="self-start">
          Ver mi cuenta
        </ButtonLink>
      </section>

      {/* Mora (E09): lo que bloquea hoy o, en el aviso previo, desde cuándo. Un comprobante en validación lo suspende. */}
      {mora && mora.blocked.length > 0 && (
        <Banner tone="error">
          <p className="font-semibold">Tienes {cuotasVencidas(a!.overdueCount)}</p>
          <p>{textoBloqueo(mora)}</p>
        </Banner>
      )}
      {mora && mora.blocked.length === 0 && mora.upcoming.length > 0 && mora.appliesFrom && a!.status === "overdue" && (
        <Banner tone="warning">{textoAvisoPrevio(mora, diasHasta(mora.appliesFrom))}</Banner>
      )}

      {/* F6: registrar vehículos y visitantes, reservar y PQRS es solo de quien vive en la unidad. */}
      {h.livesInUnit && (
        <nav aria-label="Accesos rápidos" className="grid grid-cols-2 gap-3 tablet:grid-cols-4">
          {accesos.map((x) => {
            const Icono = x.icon;
            // En mora, lo bloqueado se ve, sin enlace (como en el prototipo).
            if (bloqueados.has(x.href))
              return (
                <div key={x.href} aria-disabled="true" className="flex min-h-24 flex-col justify-between gap-3 rounded-lg bg-surface shadow-card p-4 text-text-tertiary">
                  <span aria-hidden className="flex size-10 items-center justify-center rounded-md bg-surface-subtle">
                    <Lock size={24} />
                  </span>
                  <span className="flex flex-col">
                    <span className="type-label">{x.label}</span>
                    <span className="type-caption">Bloqueado por mora</span>
                  </span>
                </div>
              );
            return (
              <Link key={x.href} href={x.href} className="flex min-h-24 flex-col justify-between gap-3 rounded-lg bg-surface shadow-card p-4 hover:bg-primary-tint/60 active:bg-primary-tint">
                <span aria-hidden className="flex size-10 items-center justify-center rounded-md bg-primary-tint text-primary">
                  <Icono size={24} />
                </span>
                <span className="type-label">{x.label}</span>
              </Link>
            );
          })}
        </nav>
      )}

      {fijos.map((c) => (
        <Link
          key={c.id}
          href={`/residente/comunicados/detalle?id=${c.id}`}
          className="group flex items-start gap-3 rounded-lg bg-primary-tint p-card text-primary active:bg-primary-tint/80"
        >
          <PushPin size={24} weight="fill" aria-hidden className="shrink-0" />
          <span className="flex min-w-0 flex-1 flex-col gap-1">
            <span className="type-label group-hover:underline group-hover:underline-offset-4">{c.title}</span>
            <span className="line-clamp-2 type-body-sm">{c.body}</span>
          </span>
          <CaretRight size={20} aria-hidden className="mt-1 shrink-0" />
        </Link>
      ))}

      {fin && dias <= AVISO && (
        <Banner tone={dias < 0 ? "error" : "warning"} action={esPropietario ? <ButtonLink href={`/residente/hogar?unidad=${h.unitId}`} size="sm" variant="secondary">Extender contrato</ButtonLink> : undefined}>
          {textoFinContrato({ paraPropietario: esPropietario, nombre: h.tenant ? primerNombre(h.tenant.name) : "", dias, fin: fechaCorta(fin), cierre: fechaCorta(sumarDias(fin, GRACIA)) })}
        </Banner>
      )}

      {misPasos.length > 0 && listos < misPasos.length && (
        <Panel title="Primeros pasos">
          <p className="type-body-sm text-text-secondary">
            {listos} de {misPasos.length} listos
          </p>
          <ul className="flex flex-col">
            {misPasos.map(({ paso, hecho }) => (
              <li key={paso} className="border-b-2 border-divider last:border-b-0">
                {hecho ? (
                  <p className="flex min-h-target items-center gap-3 py-2 type-body text-text-secondary">
                    <CheckCircle size={24} weight="fill" aria-hidden className="shrink-0 text-secondary" />
                    {pasos[paso].texto}
                    <span className="sr-only">(listo)</span>
                  </p>
                ) : (
                  <Link href={pasos[paso].href} className="-mx-2 flex min-h-target items-center gap-3 rounded-md px-2 py-2 type-body hover:bg-surface-hover active:bg-primary-tint">
                    <Circle size={24} aria-hidden className="shrink-0 text-text-tertiary" />
                    {pasos[paso].texto}
                    <CaretRight size={20} aria-hidden className="ml-auto text-text-tertiary" />
                  </Link>
                )}
              </li>
            ))}
          </ul>
        </Panel>
      )}
      <EncomiendasApi unitId={h.unitId} />
    </>
  );
}

/**
 * C1 › Encomiendas en portería (E07 › CU-1.07.03): solo aparece con encomiendas por recoger.
 * El código de retiro es uno por unidad, sirve para todas y va oculto hasta que el residente lo pide.
 */
function EncomiendasApi({ unitId }: { unitId: string }) {
  const listo = useRequireSession();
  const q = useMyParcels(listo, unitId);
  const [verCodigo, setVerCodigo] = useState(false);
  const paquetes = q.data?.pending ?? [];
  if (paquetes.length === 0) return null;
  return (
    <Panel title={paquetes.length === 1 ? "Tienes 1 encomienda en portería" : `Tienes ${paquetes.length} encomiendas en portería`}>
      <ul className="flex flex-col gap-1 type-body">
        {paquetes.map((e, i) => (
          <li key={`${e.arrivedAt}-${i}`}>
            {textoTipo[KIND_A_TIPO[e.kind]]}
            {e.sender ? ` de ${e.sender}` : ""}
          </li>
        ))}
      </ul>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <dl className="flex flex-col gap-1">
          <dt className="type-caption text-text-tertiary">Código de retiro</dt>
          <dd aria-live="polite" className="type-title-1 tabular-nums tracking-code">
            {verCodigo ? q.data?.pickupCode : <span aria-label="Oculto">••••</span>}
          </dd>
        </dl>
        <Button variant="secondary" size="sm" icon={verCodigo ? EyeSlash : Eye} aria-pressed={verCodigo} onClick={() => setVerCodigo((v) => !v)}>
          {verCodigo ? "Ocultar" : "Ver código"}
        </Button>
      </div>
      <p className="type-body-sm text-text-secondary">Sirve para todas. Si otra persona las recoge, compártele el código.</p>
    </Panel>
  );
}
