"use client";

import { useState } from "react";
import { Chulo } from "@/components/ui/Movimiento";
import { Link } from "@/i18n/navigation";
import { ArrowRight, CalendarBlank, CaretRight, ChatCircleText, CheckCircle, Circle, Eye, EyeSlash, Lock, PushPin, QrCode, Receipt } from "@phosphor-icons/react";
import { AHORA, conjunto, pagos, resumenCuenta, type EstadoCuenta } from "@/data";
import { useDemo } from "@/lib/demo/store";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { cx, formatCOP } from "@/lib/format";
import { fechaCorta } from "@/lib/fechas";
import { Brillo, conBrillo } from "@/components/ui/Brillo";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Panel } from "@/app/_wireframes/Shell";
import { USE_DEMO_DATA } from "@/lib/constants";
import { InicioApi } from "./InicioApi";
import { primerNombre, textoFinContrato } from "../../administradora/residentes/datos";
import { comunicadosPara, esImportante } from "../../administradora/comunicados/datos";
import { codigoDe, encomiendasIniciales, porEntregar, textoTipo } from "../../porteria/encomiendas/datos";
import { AVISO, GRACIA, diasHasta, hogarDe, sumarDias, type Escenario, type Paso } from "../hogar/hogar";

export const accesos = [
  { href: "/residente/visitantes/nuevo", label: "Invitar visitante", icon: QrCode, mora: conjunto.reglas.bloquearVisitantesPorMora },
  { href: "/residente/mi-cuenta", label: "Reportar pago", icon: Receipt, mora: false },
  { href: "/residente/reservas/nueva", label: "Reservar zona", icon: CalendarBlank, mora: conjunto.reglas.bloquearReservasPorMora },
  { href: "/residente/pqrs/nueva", label: "Crear PQRS", icon: ChatCircleText, mora: false },
];

/** Lo que bloquea la mora según las reglas del conjunto (F9a). */
const bloqueos = [conjunto.reglas.bloquearReservasPorMora && "reservar zonas comunes", conjunto.reglas.bloquearVisitantesPorMora && "registrar visitantes"].filter(Boolean).join(" y ");

/**
 * Escenarios de cuenta en Inicio (datos de ejemplo): «En mora» es A-303 (2 cuotas vencidas, bloqueo activo)
 * y «Aviso antes del bloqueo» es A-502 (1 cuota vencida).
 */
const unidadDeCuenta: Record<string, string> = { mora: "A-303", "aviso-bloqueo": "A-502" };
/** Supuesto: fecha en que la segunda cuota vence y entra el bloqueo, 5 días después de hoy (diasAvisoPrevioBloqueo). */
const FECHA_BLOQUEO = "2026-12-16";

const textoCuota: Record<EstadoCuenta, string> = {
  pagado: "Pagaste Diciembre. La próxima cuota llega el 1 de Enero.",
  pendiente: "La cuota de Diciembre está por pagar. Cuando pagues, reporta el comprobante aquí.",
  pago_en_validacion: "Tu comprobante está en validación. Te avisamos cuando lo revisen.",
  en_mora: "Tienes cuotas vencidas. Ponte al día para evitar restricciones.",
};

export const pasos: Record<Paso, { texto: string; href: string }> = {
  vehiculo: { texto: "Registra tu vehículo", href: "/residente/vehiculos/nuevo" },
  familia: { texto: "Agrega a quienes viven contigo", href: "/residente/hogar" },
  arrendatario: { texto: "Invita a tu arrendatario", href: "/residente/hogar/arrendatario" },
};

export function Inicio({ escenario, estado, nuevo, unidad }: { escenario: Escenario; estado: string; nuevo: boolean; unidad?: string }) {
  if (!USE_DEMO_DATA) return <InicioApi nuevo={nuevo} unidad={unidad} />;
  return <InicioDemo escenario={escenario} estado={estado} nuevo={nuevo} />;
}

function InicioDemo({ escenario, estado, nuevo }: { escenario: Escenario; estado: string; nuevo: boolean }) {
  const h = hogarDe(escenario);
  const [hechos] = useState<Paso[]>(nuevo ? [] : h.hechos);
  // Decisión 2026-12-11: el código de retiro se ve solo al tocarlo, para que no quede a la vista.
  const [verCodigo, setVerCodigo] = useState(false);
  // Con datos, la cuenta y las encomiendas salen del almacén de la demo: lo que valida la administradora
  // o entrega portería se ve aquí. Los escenarios de la barra de estados usan los datos de ejemplo.
  const demo = useDemo();
  const vivo = estado === "normal" || estado === "completo" || estado === "sin-conexion";
  const listaPagos = vivo ? demo.pagos : pagos;
  const listaEncomiendas = vivo ? demo.encomiendas : encomiendasIniciales;
  const unidadCuenta = unidadDeCuenta[estado] ?? h.unidad;
  const r = resumenCuenta(unidadCuenta, AHORA, listaPagos);
  const offline = estado === "sin-conexion";
  const enMora = estado === "mora";
  // F8: el comunicado importante queda fijo arriba hasta la fecha que eligió la administradora.
  const fijos = estado === "cargando" ? [] : comunicadosPara(h.yo.id).filter(esImportante);
  const paquetes = estado === "cargando" ? [] : porEntregar(listaEncomiendas).filter((e) => e.unidadId === h.unidad);

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href={`/residente/inicio?escenario=${escenario}`} size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No se pudo cargar tu inicio. Revisa la conexión e intenta de nuevo.
      </Banner>
    );
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={`/residente/inicio?escenario=${escenario}`} />;

  const cargando = estado === "cargando";
  // El propietario que no vive ahí solo ve cuotas y arrendatarios (F6).
  const misPasos: Paso[] = h.yo.viveEnLaUnidad ? ["vehiculo", "familia"] : h.yo.rol === "propietario" ? ["arrendatario"] : [];
  const listos = misPasos.filter((p) => hechos.includes(p)).length;
  const completo = listos === misPasos.length || estado === "completo";

  const fin = h.yo.rol === "arrendatario" ? h.yo.finContrato : h.arrendatario?.finContrato;
  const dias = fin ? diasHasta(fin) : Infinity;

  return (
    <>
      {nuevo && (
        <p role="status" className="flex items-start gap-2 type-body">
          {/* K3: cuenta activada, el chulo se dibuja. */}
          <Chulo size={24} className="text-secondary" />
          Tu cuenta está activa.
        </p>
      )}

      {offline && <SinConexion />}

      {/* Dirección B: lo primero que busca el residente es si está al día. Es la tarjeta destacada de la pantalla: azul noche con Brillo. */}
      <section data-surface="dark" aria-labelledby="t-cuota" className={cx("flex flex-col gap-4 rounded-lg bg-primary p-card text-on-primary", conBrillo)}>
        <Brillo />
        <h2 id="t-cuota" className="type-label text-on-primary/80">
          Mi cuota
        </h2>
        {cargando ? (
          <div aria-busy="true" className="flex flex-col gap-2">
            <span className="sr-only">Cargando</span>
            <span className="h-10 w-1/2 animate-skeleton rounded-md bg-white/20" />
          </div>
        ) : (
          <>
            <p className="type-display tabular-nums">{r.saldoPendiente > 0 ? formatCOP(r.saldoPendiente) : "Al día"}</p>
            <p className="type-body-sm text-on-primary">{textoCuota[r.estado]}</p>
          </>
        )}
        <ButtonLink href="/residente/mi-cuenta" variant="inverse" icon={ArrowRight} className="self-start">
          Ver mi cuenta
        </ButtonLink>
      </section>

      {enMora && r.bloqueosActivos && (
        <Banner tone="error">
          <p className="font-semibold">Tienes {r.cuotasVencidas} cuotas vencidas</p>
          <p>Mientras te pones al día, no puedes {bloqueos}. Tu acceso y el de tu familia no cambian.</p>
        </Banner>
      )}

      {estado === "aviso-bloqueo" && (
        <Banner tone="warning">
          En {conjunto.reglas.diasAvisoPrevioBloqueo} días, el {fechaCorta(FECHA_BLOQUEO)}, tendrás {conjunto.reglas.cuotasVencidasParaBloqueo} cuotas vencidas y ya no podrás {bloqueos}. Ponte al día antes para evitarlo.
        </Banner>
      )}

      {h.yo.viveEnLaUnidad && (
        <nav aria-label="Accesos rápidos" className="grid grid-cols-2 gap-3 tablet:grid-cols-4">
          {accesos.map((a) => {
            const Icono = a.icon;
            // Sin conexión, las acciones que escriben se deshabilitan (E4). En mora, lo bloqueado se ve, sin enlace.
            const bloqueado = enMora && a.mora;
            if (offline || bloqueado)
              return (
                <div key={a.href} aria-disabled="true" className="flex min-h-24 flex-col justify-between gap-3 rounded-lg bg-surface shadow-card p-4 text-text-tertiary">
                  <span aria-hidden className="flex size-10 items-center justify-center rounded-md bg-surface-subtle">
                    {bloqueado ? <Lock size={24} /> : <Icono size={24} />}
                  </span>
                  <span className="flex flex-col">
                    <span className="type-label">{a.label}</span>
                    {bloqueado && <span className="type-caption">Bloqueado por mora</span>}
                  </span>
                </div>
              );
            return (
              <Link key={a.href} href={a.href} className="flex min-h-24 flex-col justify-between gap-3 rounded-lg bg-surface shadow-card p-4 hover:bg-primary-tint/60 active:bg-primary-tint">
                {/* Punto 4: el ícono va en recuadro con tinte, como el título de las tarjetas. */}
                <span aria-hidden className="flex size-10 items-center justify-center rounded-md bg-primary-tint text-primary">
                  <Icono size={24} />
                </span>
                <span className="type-label">{a.label}</span>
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
            <span className="type-label group-hover:underline group-hover:underline-offset-4">{c.titulo}</span>
            <span className="line-clamp-2 type-body-sm">{c.texto}</span>
          </span>
          <CaretRight size={20} aria-hidden className="mt-1 shrink-0" />
        </Link>
      ))}

      {!cargando && fin && dias <= AVISO && (
        <Banner tone={dias < 0 ? "error" : "warning"} action={h.yo.rol === "propietario" ? <ButtonLink href={`/residente/hogar?escenario=${escenario}`} size="sm" variant="secondary">Extender contrato</ButtonLink> : undefined}>
          {textoFinContrato({ paraPropietario: h.yo.rol === "propietario", nombre: h.arrendatario ? primerNombre(h.arrendatario.nombre) : "", dias, fin: fechaCorta(fin), cierre: fechaCorta(sumarDias(fin, GRACIA)) })}
        </Banner>
      )}

      {!completo && misPasos.length > 0 && (
        <Panel title="Primeros pasos">
          <p className="type-body-sm text-text-secondary">
            {listos} de {misPasos.length} listos
          </p>
          <ul className="flex flex-col">
            {misPasos.map((p) => {
              const hecho = hechos.includes(p);
              return (
                <li key={p} className="border-b-2 border-divider last:border-b-0">
                  {hecho ? (
                    <p className="flex min-h-target items-center gap-3 py-2 type-body text-text-secondary">
                      <CheckCircle size={24} weight="fill" aria-hidden className="shrink-0 text-secondary" />
                      {pasos[p].texto}
                      <span className="sr-only">(listo)</span>
                    </p>
                  ) : (
                    <Link href={pasos[p].href} className="-mx-2 flex min-h-target items-center gap-3 rounded-md px-2 py-2 type-body hover:bg-surface-hover active:bg-primary-tint">
                      <Circle size={24} aria-hidden className="shrink-0 text-text-tertiary" />
                      {pasos[p].texto}
                      <CaretRight size={20} aria-hidden className="ml-auto text-text-tertiary" />
                    </Link>
                  )}
                </li>
              );
            })}
          </ul>
        </Panel>
      )}

      {paquetes.length > 0 && (
        <Panel title={paquetes.length === 1 ? "Tienes 1 encomienda en portería" : `Tienes ${paquetes.length} encomiendas en portería`}>
          <ul className="flex flex-col gap-1 type-body">
            {paquetes.map((e) => (
              <li key={e.id}>
                {textoTipo[e.tipo]}
                {e.remitente ? ` de ${e.remitente}` : ""}
              </li>
            ))}
          </ul>
          <div className="flex flex-wrap items-end justify-between gap-4">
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
          <p className="type-body-sm text-text-secondary">Sirve para todas. Si otra persona las recoge, compártele el código.</p>
        </Panel>
      )}

    </>
  );
}
