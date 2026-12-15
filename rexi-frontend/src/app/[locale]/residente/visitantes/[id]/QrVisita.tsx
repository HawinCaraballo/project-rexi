"use client";

import { Estado } from "@/components/ui/Estado";
import { useState } from "react";
import { CheckCircle, Copy, WhatsappLogo } from "@phosphor-icons/react";
import { AHORA, conjunto, estadoQR, type EstadoQR, type Visita } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { ErrorAccion } from "@/components/ui/Estados";
import { Select } from "@/components/ui/Field";
import { horaCorta } from "@/lib/fechas";
import { cx } from "@/lib/format";
import { actualizarDemo } from "@/lib/demo/store";
import { textoEstado, vigencia } from "../visitas";
import { ButtonGroup } from "@/components/ui/ButtonGroup";

/** Wireframe: cuadrícula que ocupa el lugar del QR real (se genera en producción). */
function patron(codigo: string, n: number): boolean[] {
  let seed = [...codigo].reduce((s, c) => (s * 31 + c.charCodeAt(0)) % 2147483648, 7);
  return Array.from({ length: n * n }, () => {
    seed = (seed * 1103515245 + 12345) % 2147483648;
    return seed % 3 === 0;
  });
}

const HORA = 3600_000;

/**
 * Extender una visita de una vez (F4 P9): nunca más de 24 horas desde la entrada,
 * o desde el inicio si aún no entra. Opciones en horas desde ahora, recortadas al tope.
 */
function opcionesExtension(v: Visita, ahora: number = new Date(AHORA).getTime(), maxHoras: number = conjunto.reglas.duracionMaximaVisitaHoras): string[] {
  const base = new Date(v.entrada ?? v.inicio).getTime();
  const tope = base + maxHoras * HORA;
  if (tope <= ahora) return [];
  const fechas = [1, 2, 4, 8].map((h) => Math.min(ahora + h * HORA, tope));
  return [...new Set(fechas)].map((t) => new Date(t).toISOString());
}

function QrMuestra({ codigo }: { codigo: string }) {
  const n = 21;
  const celdas = patron(codigo, n);
  const esquina = (x: number, y: number) => [0, n - 7].some((a) => [0, n - 7].some((b) => !(a === n - 7 && b === n - 7) && x >= a && x < a + 7 && y >= b && y < b + 7));
  return (
    <svg viewBox={`0 0 ${n} ${n}`} role="img" aria-label="Código QR de la visita" className="size-56 rounded-md bg-white p-4" shapeRendering="crispEdges">
      {celdas.map((on, i) => {
        const x = i % n;
        const y = Math.floor(i / n);
        if (esquina(x, y)) return null;
        return on ? <rect key={i} x={x} y={y} width={1} height={1} className="fill-text" /> : null;
      })}
      {[
        [0, 0],
        [n - 7, 0],
        [0, n - 7],
      ].map(([x, y]) => (
        <g key={`${x}-${y}`} className="fill-text">
          <path d={`M${x} ${y}h7v7h-7z M${x + 1} ${y + 1}v5h5v-5z`} fillRule="evenodd" />
          <rect x={x + 2} y={y + 2} width={3} height={3} />
        </g>
      ))}
    </svg>
  );
}

/** Con API: el estado lo decide el backend, la hora es la real y cancelar o extender guardan (devuelven si se pudo). */
export interface QrApi {
  estado: EstadoQR;
  hoy: string;
  ahora: number;
  maxHoras: number;
  enlace: string;
  cancelar: () => Promise<boolean>;
  extender: (fin: string) => Promise<boolean>;
}

export function QrVisita({ visita, nuevo, fallar = false, api }: { visita: Visita; nuevo: boolean; fallar?: boolean; api?: QrApi }) {
  const [trabajando, setTrabajando] = useState(false);
  // E1: con «fallar», cancelar y extender fallan la primera vez; el diálogo queda abierto con «Reintentar».
  const [falloCancelar, setFalloCancelar] = useState(false);
  const [falloExtender, setFalloExtender] = useState(false);
  // Cancelar y extender escriben en el almacén de la demo: portería lo ve al instante.
  const cancelada = visita.cancelada;
  const cambiar = (cambio: Partial<Visita>) =>
    actualizarDemo((d) => ({ ...d, visitas: d.visitas.map((v) => (v.id === visita.id ? { ...v, ...cambio } : v)) }));
  const [copiado, setCopiado] = useState(false);
  const [confirmar, setConfirmar] = useState(false);
  const fin = visita.fin;
  const [extender, setExtender] = useState(false);
  const [extendida, setExtendida] = useState(false);
  const actual = visita;
  const e = api ? api.estado : cancelada ? "cancelado" : estadoQR(actual);
  const opciones = visita.tipo === "puntual" ? (api ? opcionesExtension(visita, api.ahora, api.maxHoras) : opcionesExtension(visita)) : [];
  const activo = e !== "cancelado" && e !== "vencido";
  const enlace = api?.enlace ?? `https://rexi.example.com/v/${visita.codigoCorto}`;
  const mensaje = `Hola ${visita.nombreVisitante.split(" ")[0]}, este es tu pase para entrar: ${enlace}`;

  return (
    <div className="flex flex-col gap-6">
      {nuevo && !cancelada && (
        <p className="flex items-center gap-2 type-body" role="status">
          <CheckCircle size={24} aria-hidden className="text-secondary" />
          QR creado. Compártelo con tu visita.
        </p>
      )}
      {extendida && e === "vigente" && (
        <p className="flex items-center gap-2 type-body" role="status">
          <CheckCircle size={24} aria-hidden className="text-secondary" />
          Visita extendida hasta las {horaCorta(fin!)}. El mismo QR sigue sirviendo.
        </p>
      )}
      {e === "cancelado" && <Banner tone="info">Visita cancelada. El QR ya no sirve en portería.</Banner>}
      {e === "vencido" &&
        (opciones.length ? (
          <Banner tone="info" action={<Button size="sm" onClick={() => setExtender(true)}>Extender visita</Button>}>
            Este QR venció. Puedes extenderlo hasta completar 24 horas desde {visita.entrada ? "que entró" : "el inicio"}.
          </Banner>
        ) : (
          <Banner tone="info" action={<ButtonLink href="/residente/visitantes/nuevo" size="sm" variant="secondary">Registrar de nuevo</ButtonLink>}>
            {visita.tipo === "puntual" ? "Este QR venció y ya cumplió el máximo de 24 horas." : "Este QR venció."} Si vuelve a venir, regístralo de nuevo.
          </Banner>
        ))}

      {/* K2: al crear el QR, solo la tarjeta sube 8 px y aparece en 400 ms. */}
      <section className={cx("flex flex-col items-center gap-4 rounded-lg bg-surface shadow-card p-card text-center", nuevo && "animate-[rise-in_var(--duration-emphasis)_var(--ease-enter)]")}>
        <div className={activo ? undefined : "opacity-(--opacity-disabled)"}>
          <QrMuestra codigo={visita.codigoQR} />
        </div>
        <div className="flex flex-col gap-1">
          <p className="type-caption text-text-tertiary">Código para portería</p>
          <p className="type-title-2 tracking-code tabular-nums">{visita.codigoCorto}</p>
        </div>
        <dl className="grid w-full grid-cols-2 gap-4 border-t-2 border-divider pt-4 text-left">
          <div className="flex flex-col gap-1">
            <dt className="type-caption text-text-tertiary">Visitante</dt>
            <dd className="type-body">{visita.nombreVisitante}</dd>
          </div>
          <div className="flex flex-col gap-1">
            <dt className="type-caption text-text-tertiary">Estado</dt>
            <dd className="type-body">
              <Estado>{visita.entrada && !visita.salida && activo ? `Adentro desde ${horaCorta(visita.entrada)}` : textoEstado[e]}</Estado>
            </dd>
          </div>
          <div className="flex flex-col gap-1">
            <dt className="type-caption text-text-tertiary">Vigencia</dt>
            <dd className="type-body">{vigencia(actual, api?.hoy)}</dd>
          </div>
          <div className="flex flex-col gap-1">
            <dt className="type-caption text-text-tertiary">Vehículo</dt>
            <dd className="type-body">{visita.placa ?? "A pie"}</dd>
          </div>
        </dl>
      </section>

      {activo && (
        // «Cancelar visita» va aparte, 24 px debajo y a la izquierda, para que no se toque por error junto a compartir.
        <div className="flex flex-col gap-6">
          <ButtonGroup>
            <ButtonLink href={`https://wa.me/?text=${encodeURIComponent(mensaje)}`} target="_blank" rel="noreferrer" icon={WhatsappLogo} block>
              Compartir por WhatsApp
            </ButtonLink>
            <Button
              variant="ghost"
              icon={copiado ? CheckCircle : Copy}
              block
              onClick={async () => {
                await navigator.clipboard?.writeText(enlace).catch(() => {});
                setCopiado(true);
              }}
            >
              {copiado ? "Enlace copiado" : "Copiar enlace"}
            </Button>
          </ButtonGroup>
          <Button variant="ghost" onClick={() => setConfirmar(true)} className="-ml-4 self-start">
            Cancelar visita
          </Button>
        </div>
      )}
      <span className="sr-only" aria-live="polite">
        {copiado ? "Enlace copiado" : ""}
      </span>

      <Dialog
        open={extender}
        onOpenChange={setExtender}
        title="Extender visita"
        description={`${visita.nombreVisitante}. Máximo 24 horas desde ${visita.entrada ? `que entró, a las ${horaCorta(visita.entrada)}` : "el inicio"}.`}
        footer={
          <>
            <Button type="submit" form="form-extender" loading={trabajando}>
              {falloExtender ? "Reintentar" : "Extender"}
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        <form
          id="form-extender"
          noValidate
          className="flex flex-col gap-4"
          onSubmit={(ev) => {
            ev.preventDefault();
            if (fallar && !falloExtender) return setFalloExtender(true);
            const hasta = String(new FormData(ev.currentTarget).get("hasta"));
            if (api) {
              setTrabajando(true);
              void api.extender(hasta).then((ok) => {
                setTrabajando(false);
                setFalloExtender(!ok);
                if (!ok) return;
                setExtendida(true);
                setExtender(false);
              });
              return;
            }
            cambiar({ fin: hasta });
            setExtendida(true);
            setExtender(false);
          }}
        >
          {falloExtender && <ErrorAccion que="extender la visita" />}
          <Select label="Hasta" name="hasta" defaultValue={opciones[1] ?? opciones[0]}>
            {opciones.map((o) => (
              <option key={o} value={o}>
                {horaCorta(o)}
              </option>
            ))}
          </Select>
        </form>
      </Dialog>

      <Dialog
        open={confirmar}
        onOpenChange={setConfirmar}
        title="¿Cancelar la visita?"
        description={`El QR de ${visita.nombreVisitante} deja de servir al instante.`}
        footer={
          <>
            <Button
              variant="danger"
              loading={trabajando}
              onClick={() => {
                if (fallar && !falloCancelar) return setFalloCancelar(true);
                if (api) {
                  setTrabajando(true);
                  void api.cancelar().then((ok) => {
                    setTrabajando(false);
                    setFalloCancelar(!ok);
                    if (ok) setConfirmar(false);
                  });
                  return;
                }
                cambiar({ cancelada: true });
                setConfirmar(false);
              }}
            >
              {falloCancelar ? "Reintentar" : "Cancelar visita"}
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Volver</Button>
            </DialogClose>
          </>
        }
      >
        {falloCancelar ? <ErrorAccion que="cancelar la visita" /> : null}
      </Dialog>
    </div>
  );
}
