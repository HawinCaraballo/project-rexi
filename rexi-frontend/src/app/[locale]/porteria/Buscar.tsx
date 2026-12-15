"use client";

import { useMemo, useRef, useState, type FormEvent } from "react";
import { Car, MagnifyingGlass, Package, PencilSimple, Phone, UsersThree } from "@phosphor-icons/react";
import {
  AHORA,
  conjunto,
  cuposOcupados,
  estadoQR,
  estaAdentro,
  residentes,
  residentesDeUnidad,
  resumenCuenta,
  unidadPorId,
  unidades,
  visitas as visitasEjemplo,
  visitasAdentro,
  type Residente,
  type Visita,
} from "@/data";
import { actualizarDemo, idDemo, useDemo, type EstadoDemo } from "@/lib/demo/store";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Combobox } from "@/components/ui/Combobox";
import { Field, Select, TextArea } from "@/components/ui/Field";
import { GuardResult, type GuardOutcome } from "@/components/ui/GuardResult";
import { UndoToast } from "@/components/ui/UndoToast";
import { horaCorta } from "@/lib/fechas";
import { Panel } from "@/app/_wireframes/Shell";
import { textoEvento, type Evento } from "./bitacora/datos";
import { porEntregar } from "./encomiendas/datos";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { USE_DEMO_DATA } from "@/lib/constants";
import { BuscarApi, ResumenTurnoApi } from "./BuscarApi";

/** Vehículos y visitas salen del almacén de la demo (`useDemo()`): lo que registra el residente y aprueba la administración. */
type Vehiculo = EstadoDemo["vehiculos"][number];
type Datos = Pick<EstadoDemo, "vehiculos" | "visitas">;
type Hallazgo = { tipo: "vehiculo"; v: Vehiculo } | { tipo: "residente"; r: Residente } | { tipo: "visita"; v: Visita };
type Vista =
  | { tipo: "inicio" }
  | { tipo: "resultado"; h: Hallazgo }
  | { tipo: "varios"; lista: Hallazgo[] }
  | { tipo: "nada"; buscado: string; sugerencias: string[]; motivo?: string }
  | { tipo: "verificar" }
  | { tipo: "elegir-unidad" }
  | { tipo: "llamar"; unidad: string; visitante?: string }
  | { tipo: "rapido"; unidad: string; visitante?: string }
  | { tipo: "denegado"; detail: string; note: string; nombre: string; unidad: string }
  | { tipo: "urgencia"; nombre: string; unidad: string }
  | { tipo: "tiempo"; buscado: string }
  | { tipo: "corregir" };

const norm = (s: string) => s.replace(/[\s.-]/g, "").toUpperCase();
const digitos = (s: string) => s.replace(/\D/g, "");
const placasConocidas = ({ vehiculos, visitas }: Datos) => [...vehiculos.map((v) => v.placa), ...visitas.flatMap((v) => (v.placa ? [v.placa] : []))];

/** Visitas esperadas hoy en la unidad que aún no entran (M03): al buscar por unidad, antes de llamar. */
function esperadasHoy(unidad: string, visitas: Visita[]): Visita[] {
  return visitas.filter((v) => v.unidadId === unidad && !v.entrada && ["vigente", "aun_no_vigente"].includes(estadoQR(v)) && (v.tipo === "frecuente" || v.inicio.slice(0, 10) === AHORA.slice(0, 10)));
}

/** M04: la placa de la visita es de un vehículo aprobado de la misma unidad. */
const placaDeLaUnidad = (v: Visita, vehiculos: Vehiculo[]) => Boolean(v.placa && vehiculos.some((x) => x.placa === v.placa && x.unidadId === v.unidadId && x.estado === "aprobado"));

/** Escenario «Placa de visita de la misma unidad»: visita inventada con la placa de un vehículo aprobado de su unidad. */
function visitaMismaUnidad(vehiculos: Vehiculo[]): Visita {
  const carro = vehiculos.find((x) => x.estado === "aprobado")!;
  return { ...visitasEjemplo[0], id: "vis-misma", unidadId: carro.unidadId, placa: carro.placa, nombreVisitante: "Andrés Felipe Cuello", codigoCorto: "T4K8B2" };
}

/** Placas que difieren en un solo carácter: «¿Quisiste decir…?». */
function parecidas(q: string, d: Datos): string[] {
  return [...new Set(placasConocidas(d))].filter((p) => p.length === q.length && p !== q && [...p].filter((c, i) => c !== q[i]).length === 1).slice(0, 3);
}

/** F9c: sin conexión se busca en la lista descargada (residentes, vehículos aprobados y QR del día). */
function buscar(d: Datos, texto: string, sinConexion = false): Vista {
  const { vehiculos, visitas } = d;
  const q = norm(texto);
  if (!q) return { tipo: "inicio" };
  const visita = visitas.find((v) => v.codigoCorto === q || v.codigoQR.toUpperCase() === q);
  if (visita) return { tipo: "resultado", h: { tipo: "visita", v: visita } };
  if (unidadPorId(q.replace(/^([AB])(\d)/, "$1-$2"))) return { tipo: "llamar", unidad: q.replace(/^([AB])(\d)/, "$1-$2") };

  const lista: Hallazgo[] = [
    ...vehiculos.filter((v) => v.placa === q && (sinConexion ? v.estado === "aprobado" : true)).map((v) => ({ tipo: "vehiculo" as const, v })),
    ...visitas.filter((v) => v.placa === q).map((v) => ({ tipo: "visita" as const, v })),
    ...residentes
      .filter((r) => digitos(q).length >= 6 && digitos(r.documento) === digitos(q))
      .map((r) => ({ tipo: "residente" as const, r })),
  ];
  if (lista.length === 1) return { tipo: "resultado", h: lista[0] };
  // Visita y vehículo de la misma unidad con la misma placa: manda la visita, que ya trae la nota.
  const mismaUnidad = lista.find((h): h is Extract<Hallazgo, { tipo: "visita" }> => h.tipo === "visita" && placaDeLaUnidad(h.v, vehiculos));
  if (mismaUnidad && lista.every((h) => h.tipo !== "residente" && h.v.unidadId === mismaUnidad.v.unidadId)) return { tipo: "resultado", h: mismaUnidad };
  if (lista.length > 1) return { tipo: "varios", lista };
  const pendiente = sinConexion && vehiculos.find((v) => v.placa === q);
  return { tipo: "nada", buscado: q, sugerencias: parecidas(q, d), motivo: pendiente ? "Sin conexión solo están los vehículos aprobados. Si dice ser residente, verifica su documento" : undefined };
}

/** Guion que no parte la línea: «B-402» no se corta en el resultado. */
const u = (id: string) => id.replace("-", "\u2011");
const clave = (h: Hallazgo) => (h.tipo === "residente" ? h.r.id : h.v.id);
const etiqueta = (h: Hallazgo) =>
  h.tipo === "vehiculo" ? `${h.v.placa} | Vehículo de ${h.v.unidadId}${h.v.estado === "por_aprobar" ? ", por aprobar" : ""}` : h.tipo === "residente" ? `${h.r.nombre} | ${h.r.unidadId}` : `${h.v.nombreVisitante} | Visita a ${h.v.unidadId}`;

/** Sin O, 0, I ni 1, que se confunden al dictarlos. */
const LETRAS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
function codigoCortoNuevo(visitas: Visita[]): string {
  const usados = new Set(visitas.map((v) => v.codigoCorto));
  for (;;) {
    const c = Array.from({ length: 6 }, () => LETRAS[Math.floor(Math.random() * LETRAS.length)]).join("");
    if (!usados.has(c)) return c;
  }
}

/** Fecha ISO con la zona de Bogotá (-05:00), como los datos de ejemplo. */
const enBogota = (ms: number) => `${new Date(ms - 5 * 3600_000).toISOString().slice(0, 19)}-05:00`;

/** Lectura rápida del turno (encabezado de portería), con los datos del almacén de la demo. */
export function ResumenTurno() {
  return USE_DEMO_DATA ? <ResumenTurnoDemo /> : <ResumenTurnoApi />;
}

function ResumenTurnoDemo() {
  const demo = useDemo();
  return (
    <dl aria-label="Ahora en el conjunto" className="grid grid-cols-1 divide-y-2 divide-divider rounded-lg bg-surface shadow-card tablet:grid-cols-3 tablet:divide-x-2 tablet:divide-y-0">
      {[
        { label: "Visitantes adentro", valor: String(visitasAdentro(AHORA, demo.visitas).length), icon: UsersThree },
        { label: "Cupos de visitantes", valor: `${cuposOcupados(demo.visitas)} de ${conjunto.reglas.cupoParqueaderoVisitantes}`, icon: Car },
        { label: "Encomiendas por entregar", valor: String(porEntregar(demo.encomiendas).length), icon: Package },
      ].map((d) => {
        const Icono = d.icon;
        return (
          // Dentro de <dl> cada grupo solo lleva <dt> y <dd>: el ícono va dentro del <dt>.
          <div key={d.label} className="grid grid-cols-[auto_1fr] items-center gap-x-4 gap-y-1 p-card">
            <dt className="contents">
              <Icono size={24} aria-hidden className="row-span-2 shrink-0 text-text-secondary" />
              <span className="type-body-sm text-text-secondary">{d.label}</span>
            </dt>
            <dd className="col-start-2 type-title-2 tabular-nums">{d.valor}</dd>
          </div>
        );
      })}
    </dl>
  );
}

export function Buscar({ estado }: { estado: string }) {
  return USE_DEMO_DATA ? <BuscarDemo estado={estado} /> : <BuscarApi />;
}

function BuscarDemo({ estado }: { estado: string }) {
  const input = useRef<HTMLInputElement>(null);
  const demo = useDemo();
  const datos = useMemo<Datos>(() => ({ vehiculos: demo.vehiculos, visitas: demo.visitas }), [demo.vehiculos, demo.visitas]);
  // Escenarios del prototipo que abren la pantalla en un punto del recorrido.
  const [texto, setTexto] = useState(estado === "tiempo-agotado" ? "FGH321" : estado === "por-unidad" ? "A-101" : "");
  const [vista, setVista] = useState<Vista>(() =>
    estado === "tiempo-agotado"
      ? { tipo: "tiempo", buscado: "FGH321" }
      : estado === "por-unidad"
        ? { tipo: "llamar", unidad: "A-101" }
        : estado === "placa-misma-unidad"
          ? { tipo: "resultado", h: { tipo: "visita", v: visitaMismaUnidad(demo.vehiculos) } }
          : estado === "corregir"
            ? { tipo: "corregir" }
            : { tipo: "inicio" },
  );
  // E2: el servidor tardó; el vigilante decide buscar en la lista descargada (como sin conexión).
  const [usarLista, setUsarLista] = useState(false);
  // Las visitas adentro salen del almacén (entrada sin salida). Residentes y vehículos solo quedan en la bitácora.
  const [otrosAdentro, setOtrosAdentro] = useState<Set<string>>(new Set());
  const visitasDentro = useMemo(() => new Set(demo.visitas.filter(estaAdentro).map((v) => v.id)), [demo.visitas]);
  const adentro = { has: (k: string) => visitasDentro.has(k) || otrosAdentro.has(k) };
  const [aviso, setAviso] = useState<{ msg: string; deshacer?: () => void } | null>(null);
  const moraActiva = estado === "mora";
  const sinConexion = estado === "sin-conexion" || usarLista;
  // Sin conexión no se revisa el cupo en tiempo real (F9c).
  const cuposLibres = sinConexion ? Infinity : estado === "sin-cupo" ? 0 : conjunto.reglas.cupoParqueaderoVisitantes - cuposOcupados(demo.visitas);
  const enMora = (unidad: string) => moraActiva && resumenCuenta(unidad).bloqueosActivos;

  function listo(msg: string, deshacer?: () => void) {
    // Los avisos siempre cierran con punto.
    setAviso({ msg: sinConexion ? `${msg}. Guardado en este equipo.` : `${msg}.`, deshacer });
    setVista({ tipo: "inicio" });
    setTexto("");
    // Fila de carros: el campo queda limpio y con el foco para la siguiente placa.
    requestAnimationFrame(() => input.current?.focus());
  }

  /** Agrega un evento al inicio de la bitácora del almacén (y, si hace falta, cambia las visitas). Devuelve su id. */
  function anotar(ev: Omit<Evento, "id" | "hora">, visitas?: (l: Visita[]) => Visita[]): string {
    const evento: Evento = { id: idDemo("ev"), hora: AHORA, ...ev, ...(sinConexion ? { sinConexion: true } : {}) };
    actualizarDemo((d) => ({ ...d, eventos: [evento, ...d.eventos], visitas: visitas ? visitas(d.visitas) : d.visitas }));
    return evento.id;
  }

  /** Deshacer: quita el evento y devuelve las visitas como estaban. */
  function quitar(id: string, visitas?: (l: Visita[]) => Visita[]) {
    actualizarDemo((d) => ({ ...d, eventos: d.eventos.filter((e) => e.id !== id), visitas: visitas ? visitas(d.visitas) : d.visitas }));
  }

  const fijar = (id: string, cambio: Partial<Visita>) => (l: Visita[]) => l.map((x) => (x.id === id ? { ...x, ...cambio } : x));

  function negar(nombre: string, unidad: string, msg: string, nota?: string) {
    anotar({ tipo: "negada", quien: nombre, unidad, nota });
    listo(msg);
  }

  function alternar(h: Hallazgo, nombre: string) {
    const k = clave(h);
    const entra = !adentro.has(k);
    if (h.tipo === "visita") {
      const v = datos.visitas.find((x) => x.id === h.v.id) ?? h.v;
      const previo = { entrada: v.entrada, salida: v.salida };
      const ev = anotar(
        { tipo: entra ? "entrada" : "salida", quien: `${v.nombreVisitante} | QR`, unidad: v.unidadId, nota: entra && v.fin ? `Visita hasta las ${horaCorta(v.fin)}` : undefined },
        fijar(v.id, entra ? { entrada: AHORA, salida: undefined } : { salida: AHORA }),
      );
      listo(`${entra ? "Entrada" : "Salida"} de ${nombre} registrada`, () => quitar(ev, fijar(v.id, previo)));
      return;
    }
    const aplicar = (dentro: boolean) =>
      setOtrosAdentro((s) => {
        const n = new Set(s);
        if (dentro) n.add(k);
        else n.delete(k);
        return n;
      });
    aplicar(entra);
    const unidad = h.tipo === "vehiculo" ? h.v.unidadId : h.r.unidadId;
    const ev = anotar({
      tipo: entra ? "residente" : "salida",
      quien: h.tipo === "vehiculo" ? h.v.placa : h.r.nombre,
      unidad,
      nota: entra && h.tipo === "vehiculo" && h.v.estado === "por_aprobar" ? "Vehículo sin aprobar. Se avisó a la administración" : undefined,
    });
    listo(`${entra ? "Entrada" : "Salida"} de ${nombre} registrada`, () => {
      aplicar(!entra);
      quitar(ev);
    });
  }

  function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (estado === "tiempo-agotado" && !sinConexion && norm(texto)) return setVista({ tipo: "tiempo", buscado: norm(texto) });
    setVista(buscar(datos, texto, sinConexion));
  }

  const resultado = vista.tipo === "resultado" ? evaluar(vista.h) : null;

  function evaluar(h: Hallazgo): { outcome: GuardOutcome; detail: string; note?: string; k: string; nombre: string; puedeEntrar: boolean; llamar?: boolean; residente?: boolean; urgencia?: boolean } {
    if (h.tipo === "vehiculo" && (h.v.estado === "dado_de_baja" || h.v.estado === "rechazado"))
      return {
        outcome: "no-autorizado",
        detail: `${h.v.placa} | Unidad ${u(h.v.unidadId)}`,
        note: h.v.estado === "dado_de_baja" ? "Vehículo dado de baja" : "Vehículo rechazado por la administración",
        k: h.v.id,
        nombre: h.v.placa,
        puedeEntrar: false,
        llamar: true,
        // Puede ser el mismo residente: nunca se le niega la entrada (regla A1).
        residente: true,
      };
    if (h.tipo === "vehiculo") {
      const un = unidadPorId(h.v.unidadId)!;
      const espacio = un.parqueaderos[0] ? `Parqueadero ${u(un.parqueaderos[0])}` : "Sin parqueadero asignado";
      return {
        outcome: "autorizado",
        detail: `Vehículo residente | ${h.v.placa} | Unidad ${u(h.v.unidadId)} | ${espacio}`,
        note: h.v.estado === "por_aprobar" ? "Vehículo sin aprobar. Entra como residente; se avisó a la administración." : enMora(h.v.unidadId) ? "Comunicarse con la administración" : undefined,
        k: h.v.id,
        nombre: h.v.placa,
        puedeEntrar: true,
      };
    }
    if (h.tipo === "residente")
      return {
        outcome: "autorizado",
        detail: `${h.r.rol === "propietario" ? "Propietario" : "Arrendatario"} | ${h.r.nombre} | Unidad ${u(h.r.unidadId)}`,
        note: enMora(h.r.unidadId) ? "Comunicarse con la administración" : undefined,
        k: h.r.id,
        nombre: h.r.nombre,
        puedeEntrar: true,
      };
    // La visita como está ahora en el almacén: si el residente la canceló o la extendió, portería lo ve.
    const v = datos.visitas.find((x) => x.id === h.v.id) ?? h.v;
    const base = { k: v.id, nombre: v.nombreVisitante };
    if (v.conjuntoId === conjunto.id && enMora(v.unidadId))
      return { ...base, outcome: "no-autorizado", detail: `${v.nombreVisitante} | Visita a ${u(v.unidadId)}`, note: "Comunicarse con la administración", puedeEntrar: false, urgencia: true };
    const e = estadoQR(v);
    const motivos: Record<string, string> = {
      vencido: `QR vencido${v.fin ? `: venció a las ${horaCorta(v.fin)}` : ""}`,
      aun_no_vigente: `Aún no vigente: empieza a las ${horaCorta(v.inicio)}`,
      fuera_de_horario: `Fuera de horario: ${v.franja?.desde}–${v.franja?.hasta}`,
      cancelado: "El residente canceló la visita",
      otro_conjunto: "QR de otro conjunto",
    };
    if (e === "otro_conjunto") return { ...base, outcome: "no-autorizado", detail: v.nombreVisitante, note: motivos[e], puedeEntrar: false };
    if (e !== "vigente" && !(e === "vencido" && adentro.has(v.id)))
      return { ...base, outcome: "no-autorizado", detail: `${v.nombreVisitante} | Visita a ${u(v.unidadId)}`, note: motivos[e], puedeEntrar: false, llamar: true };
    if (adentro.has(v.id))
      return { ...base, outcome: "autorizado", detail: `${v.nombreVisitante} | Visita a ${u(v.unidadId)}`, note: `Ya registró entrada${v.entrada ? ` a las ${horaCorta(v.entrada)}` : ""}${e === "vencido" ? ". Visita vencida" : ""}`, puedeEntrar: true };
    if (placaDeLaUnidad(v, datos.vehiculos))
      return {
        ...base,
        outcome: "autorizado",
        detail: `${v.nombreVisitante} | Visita a ${u(v.unidadId)} | ${v.placa}`,
        // Supuesto: usa el parqueadero de la unidad y no ocupa un cupo de visitantes.
        note: `${v.placa} es un vehículo de ${u(v.unidadId)}. Usa el parqueadero de la unidad, no un cupo de visitantes.`,
        puedeEntrar: true,
      };
    if (v.placa && cuposLibres <= 0)
      return { ...base, outcome: "a-pie", detail: `${v.nombreVisitante} | Visita a ${u(v.unidadId)}`, note: `Sin cupo de visitantes para ${v.placa}. Entra a pie; se avisó al residente.`, puedeEntrar: true };
    return {
      ...base,
      outcome: "autorizado",
      detail: `${v.nombreVisitante} | Visita a ${u(v.unidadId)}${v.placa ? ` | ${v.placa}` : ""}${v.fin ? ` | Hasta las ${horaCorta(v.fin)}` : v.franja ? ` | Hasta las ${v.franja.hasta}` : ""}`,
      puedeEntrar: true,
    };
  }

  return (
    <div className="flex flex-col gap-6">
      {sinConexion && (
        <Banner tone="warning">
          {usarLista ? "Usas la lista descargada." : "Sin conexión."} Buscas en la lista descargada a las 9:40: residentes, vehículos aprobados y QR del día. No se revisan el cupo ni los QR creados después.
        </Banner>
      )}
      {estado === "sincronizado" && (
        <Banner tone="info" live>Volvió la conexión. Se sincronizaron los 3 registros hechos sin conexión. Uno quedó para revisión de la administración.</Banner>
      )}
      {!resultado && vista.tipo !== "denegado" && (
        <form noValidate role="search" onSubmit={onSubmit} className="flex flex-col gap-4">
          <Field
            ref={input}
            label="Buscar"
            fieldSize="lg"
            value={texto}
            onChange={(e) => setTexto(e.target.value)}
            onClear={() => {
              setTexto("");
              input.current?.focus();
            }}
            help="Placa, código bajo el QR, documento completo o unidad"
            autoCapitalize="characters"
            autoComplete="off"
            enterKeyHint="search"
            autoFocus
          />
          <Button type="submit" size="lg" icon={MagnifyingGlass} block disabled={estado === "cargando"} loading={estado === "cargando"}>
            Buscar
          </Button>
          {vista.tipo === "inicio" && (
            <Button variant="ghost" icon={PencilSimple} onClick={() => setVista({ tipo: "corregir" })} className="self-start">
              Corregir un registro
            </Button>
          )}
        </form>
      )}

      {/* E2 del servidor, distinto de sin conexión: se puede reintentar o seguir con la lista descargada. */}
      {vista.tipo === "tiempo" && (
        <Banner
          tone="error"
          action={
            <div className="flex flex-wrap gap-2">
              <Button
                size="sm"
                variant="secondary"
                onClick={() => {
                  setUsarLista(true);
                  setVista(buscar(datos, vista.buscado, true));
                }}
              >
                Usar lista descargada
              </Button>
              <Button size="sm" variant="ghost" onClick={() => setVista(buscar(datos, vista.buscado))}>
                Reintentar
              </Button>
            </div>
          }
        >
          La búsqueda tardó más de lo normal.
        </Banner>
      )}

      {vista.tipo === "corregir" && (
        <Corregir
          eventos={demo.eventos}
          onGuardar={(desc, r, motivo) => {
            anotar({ tipo: "correccion", quien: r.quien, unidad: r.unidad, nota: `${desc}. Motivo: ${motivo}` });
            listo(`${desc}. Quedó en la bitácora como «Corrección»`);
          }}
          onCancelar={() => setVista({ tipo: "inicio" })}
        />
      )}

      {resultado && vista.tipo === "resultado" && (
        <GuardResult
          fullscreen
          outcome={resultado.outcome}
          detail={resultado.detail}
          note={sinConexion ? [resultado.note, "Sin conexión: se registra en este equipo"].filter(Boolean).join(". ") : resultado.note}
          actions={
            resultado.puedeEntrar ? (
              <>
                <Button variant="inverse" size="lg" full autoFocus onClick={() => alternar(vista.h, resultado.nombre)}>
                  Registrar {adentro.has(resultado.k) ? "salida" : "entrada"}
                </Button>
                <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "inicio" })}>
                  Nueva búsqueda
                </Button>
              </>
            ) : resultado.llamar ? (
              <>
                <Button variant="inverse" size="lg" full autoFocus icon={Phone} onClick={() => setVista({ tipo: "llamar", unidad: vista.h.tipo === "residente" ? vista.h.r.unidadId : vista.h.v.unidadId, visitante: resultado.nombre })}>
                  Llamar a la unidad
                </Button>
                {resultado.residente ? (
                  <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "verificar" })}>
                    Dice ser residente
                  </Button>
                ) : (
                  <Button variant="inverse-quiet" full onClick={() => negar(resultado.nombre, vista.h.tipo === "residente" ? vista.h.r.unidadId : vista.h.v.unidadId, `Entrada de ${resultado.nombre} negada. Quedó en la bitácora`, resultado.note)}>
                    Negar entrada
                  </Button>
                )}
              </>
            ) : (
              <>
                <Button variant="inverse" size="lg" full autoFocus onClick={() => negar(resultado.nombre, vista.h.tipo === "residente" ? vista.h.r.unidadId : vista.h.v.unidadId, `Entrada de ${resultado.nombre} negada. Quedó en la bitácora`, resultado.note)}>
                  Negar entrada
                </Button>
                {resultado.urgencia ? (
                  <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "urgencia", nombre: resultado.nombre, unidad: vista.h.tipo === "residente" ? vista.h.r.unidadId : vista.h.v.unidadId })}>
                    Es una urgencia
                  </Button>
                ) : (
                  <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "inicio" })}>
                    Nueva búsqueda
                  </Button>
                )}
              </>
            )
          }
        />
      )}

      {vista.tipo === "denegado" && (
        <GuardResult
          fullscreen
          outcome="no-autorizado"
          detail={vista.detail}
          note={vista.note}
          actions={
            <>
              <Button variant="inverse" size="lg" full autoFocus onClick={() => negar(vista.nombre, vista.unidad, `Entrada de ${vista.nombre} negada. Quedó en la bitácora`, vista.note)}>
                Negar entrada
              </Button>
              <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "urgencia", nombre: vista.nombre, unidad: vista.unidad })}>
                Es una urgencia
              </Button>
            </>
          }
        />
      )}

      {vista.tipo === "varios" && (
        <Panel title="Varias coincidencias">
          <ul className="flex flex-col gap-2">
            {vista.lista.map((h) => (
              <li key={clave(h)}>
                <Button variant="secondary" full className="justify-start" onClick={() => setVista({ tipo: "resultado", h })}>
                  {etiqueta(h)}
                </Button>
              </li>
            ))}
          </ul>
        </Panel>
      )}

      {vista.tipo === "nada" && (
        <Panel title={`No se encontró ${vista.buscado}`}>
          {vista.motivo && <p className="type-body text-text-secondary">{vista.motivo}.</p>}
          {vista.sugerencias.length > 0 && (
            <div className="flex flex-col gap-2">
              <p className="type-label">¿Quisiste decir…?</p>
              <div className="flex flex-wrap gap-2">
                {vista.sugerencias.map((s) => (
                  <Button
                    key={s}
                    variant="secondary"
                    onClick={() => {
                      setTexto(s);
                      setVista(buscar(datos, s, sinConexion));
                    }}
                  >
                    {s}
                  </Button>
                ))}
              </div>
            </div>
          )}
          <ButtonGroup>
            <Button variant="secondary" onClick={() => setVista({ tipo: "elegir-unidad" })} block>
              Elegir la unidad que visita
            </Button>
            <Button variant="ghost" onClick={() => setVista({ tipo: "verificar" })} block>
              Dice ser residente
            </Button>
          </ButtonGroup>
        </Panel>
      )}

      {vista.tipo === "urgencia" && (
        <Urgencia
          nombre={vista.nombre}
          unidad={vista.unidad}
          onRegistrar={(motivo) => {
            anotar({ tipo: "urgencia", quien: `${vista.nombre === "el visitante" ? "Visitante" : vista.nombre} | ${motivo}`, unidad: vista.unidad, nota: "Se avisó a la administración" });
            listo(`Entrada por urgencia (${motivo.toLowerCase()})${vista.nombre === "el visitante" ? "" : ` de ${vista.nombre}`} a ${vista.unidad}. Quedó en la bitácora y se avisó a la administración`);
          }}
          onCancelar={() => setVista({ tipo: "inicio" })}
        />
      )}

      {vista.tipo === "elegir-unidad" && <ElegirUnidad onElegir={(u) => setVista({ tipo: "llamar", unidad: u })} onCancelar={() => setVista({ tipo: "inicio" })} />}

      {vista.tipo === "verificar" && (
        <Verificar
          onResidente={(r) => setVista({ tipo: "resultado", h: { tipo: "residente", r } })}
          onNoEsta={(u) => setVista({ tipo: "llamar", unidad: u })}
          onCancelar={() => setVista({ tipo: "inicio" })}
        />
      )}

      {vista.tipo === "llamar" && (
        <Llamar
          unidad={vista.unidad}
          esperadas={esperadasHoy(vista.unidad, datos.visitas)}
          onVisita={(v) => setVista({ tipo: "resultado", h: { tipo: "visita", v } })}
          onAutoriza={(u) =>
            enMora(u)
              ? setVista({ tipo: "denegado", detail: `Visita a ${u}`, note: "Comunicarse con la administración", nombre: vista.visitante ?? "el visitante", unidad: u })
              : setVista({ tipo: "rapido", unidad: u, visitante: vista.visitante })
          }
          onNiega={() => negar(vista.visitante ?? "Visitante sin registro", vista.unidad, "Entrada negada. Quedó en la bitácora", "La unidad no autorizó o no contestó")}
          onCambiar={(u) => setVista({ tipo: "llamar", unidad: u, visitante: vista.visitante })}
          onVolver={() => setVista({ tipo: "inicio" })}
        />
      )}

      {vista.tipo === "rapido" && (
        <Rapido
          unidad={vista.unidad}
          visitante={vista.visitante}
          sinCupo={cuposLibres <= 0}
          onRegistrar={(nombre, apie, placa, horas) => {
            // Queda como visita del almacén, adentro desde ahora: aparece en «En el conjunto ahora».
            const id = idDemo("vis");
            const nueva: Visita = {
              id,
              conjuntoId: conjunto.id,
              unidadId: vista.unidad,
              residenteId: residentesDeUnidad(vista.unidad)[0]?.id ?? "",
              tipo: "puntual",
              nombreVisitante: nombre,
              placa: !apie && placa ? placa : undefined,
              codigoQR: `rexi:visita:${id}`,
              codigoCorto: codigoCortoNuevo(datos.visitas),
              inicio: AHORA,
              fin: enBogota(new Date(AHORA).getTime() + horas * 3600_000),
              cancelada: false,
              entrada: AHORA,
            };
            const ev = anotar({ tipo: "entrada", quien: `${nombre} | Llamada`, unidad: vista.unidad, nota: "Autorizada por llamada" }, (l) => [nueva, ...l]);
            listo(`Entrada de ${nombre}${apie ? " a pie" : ""} registrada, autorizada por llamada`, () => quitar(ev, (l) => l.filter((x) => x.id !== id)));
          }}
          onCancelar={() => setVista({ tipo: "inicio" })}
        />
      )}

      <UndoToast
        duracion={10000}
        open={Boolean(aviso)}
        message={aviso?.msg ?? ""}
        onClose={() => setAviso(null)}
        onUndo={
          aviso?.deshacer
            ? () => {
                aviso.deshacer?.();
                setAviso(null);
              }
            : undefined
        }
      />
    </div>
  );
}

const opcionesUnidad = unidades.map((u) => ({ value: u.id, label: u.id }));

/** F9a: con «Bloquear visitantes por mora» activa, las urgencias entran siempre, con motivo. */
function Urgencia({ nombre, unidad, onRegistrar, onCancelar }: { nombre: string; unidad: string; onRegistrar: (motivo: string) => void; onCancelar: () => void }) {
  const [error, setError] = useState<string>();
  return (
    <Panel title={`Entrada por urgencia a ${unidad}`}>
      <p className="type-body-sm text-text-secondary">El bloqueo por mora no aplica a las urgencias. Queda en la bitácora a tu nombre y se le avisa a la administración.</p>
      <form
        noValidate
        className="flex flex-col gap-6"
        onSubmit={(e) => {
          e.preventDefault();
          const motivo = String(new FormData(e.currentTarget).get("motivo") ?? "");
          if (!motivo) {
            setError("Elige el motivo");
            (e.currentTarget.elements.namedItem("motivo") as HTMLElement).focus();
            return;
          }
          onRegistrar(motivo);
        }}
      >
        <Select label="Motivo" name="motivo" defaultValue="" error={error} required>
          <option value="" disabled>
            Elige el motivo
          </option>
          {["Salud", "Policía", "Bomberos", "Otra urgencia"].map((m) => (
            <option key={m} value={m}>
              {m}
            </option>
          ))}
        </Select>
        <ButtonGroup>
          <Button type="submit" size="lg" block>
            {nombre === "el visitante" ? "Registrar entrada" : `Registrar entrada de ${nombre}`}
          </Button>
          <Button variant="ghost" onClick={onCancelar} block>
            Cancelar
          </Button>
        </ButtonGroup>
      </form>
    </Panel>
  );
}

function ElegirUnidad({ onElegir, onCancelar }: { onElegir: (u: string) => void; onCancelar: () => void }) {
  const [u, setU] = useState<string | null>(null);
  return (
    <Panel title="¿A qué unidad va?">
      <Combobox label="Unidad" options={opcionesUnidad} value={u} onChange={setU} />
      <ButtonGroup>
        <Button size="lg" disabled={!u} onClick={() => u && onElegir(u)} block>
          Ver teléfonos
        </Button>
        <Button variant="ghost" onClick={onCancelar} block>
          Cancelar
        </Button>
      </ButtonGroup>
    </Panel>
  );
}

function Verificar({ onResidente, onNoEsta, onCancelar }: { onResidente: (r: Residente) => void; onNoEsta: (u: string) => void; onCancelar: () => void }) {
  const [u, setU] = useState<string | null>(null);
  const [doc, setDoc] = useState("");
  const [error, setError] = useState<string>();
  const [errorUnidad, setErrorUnidad] = useState<string>();
  const docRef = useRef<HTMLInputElement>(null);
  return (
    <Panel title="Verificar residente">
      <p className="type-body-sm text-text-secondary">Al residente nunca se le niega la entrada. Compara su documento con los de la unidad.</p>
      <Combobox label="Unidad" options={opcionesUnidad} value={u} onChange={setU} error={errorUnidad} required />
      <Field ref={docRef} label="Documento" inputMode="numeric" value={doc} onChange={(e) => setDoc(e.target.value)} error={error} required />
      <ButtonGroup>
        <Button
          size="lg"
          block
          onClick={() => {
            if (!u) {
              setErrorUnidad("Elige la unidad");
              return;
            }
            setErrorUnidad(undefined);
            if (digitos(doc).length < 6) {
              setError("Escribe el documento completo, solo números");
              docRef.current?.focus();
              return;
            }
            const r = residentesDeUnidad(u).find((x) => digitos(x.documento) === digitos(doc));
            if (r) onResidente(r);
            else onNoEsta(u);
          }}
        >
          Verificar
        </Button>
        <Button variant="ghost" onClick={onCancelar} block>
          Cancelar
        </Button>
      </ButtonGroup>
    </Panel>
  );
}

function Llamar({
  unidad,
  esperadas = [],
  onVisita,
  onAutoriza,
  onNiega,
  onCambiar,
  onVolver,
}: {
  unidad: string;
  esperadas?: Visita[];
  onVisita?: (v: Visita) => void;
  onAutoriza: (u: string) => void;
  onNiega: () => void;
  onCambiar: (u: string) => void;
  onVolver: () => void;
}) {
  if (!unidad) return <ElegirUnidad onElegir={onCambiar} onCancelar={onVolver} />;
  return (
    <>
    {esperadas.length > 0 && (
      <Panel title={`Esperadas hoy en ${unidad}`}>
        <ul className="flex flex-col gap-2">
          {esperadas.map((v) => (
            <li key={v.id}>
              <Button variant="secondary" full className="justify-start" onClick={() => onVisita?.(v)}>
                {v.nombreVisitante} | {v.franja ? `${v.franja.desde} a ${v.franja.hasta}` : `Desde las ${horaCorta(v.inicio)}`}
              </Button>
            </li>
          ))}
        </ul>
      </Panel>
    )}
    <Panel title={`Llamar a ${unidad}`}>
      <ul className="flex flex-col gap-2">
        {residentesDeUnidad(unidad).map((r) => (
          <li key={r.id} className="flex items-center justify-between gap-4 border-b-2 border-divider pb-2 last:border-0">
            <span className="flex flex-col">
              <span className="type-body">{r.nombre}</span>
              <span className="type-caption text-text-tertiary">{r.rol === "propietario" ? "Propietario" : "Arrendatario"}</span>
            </span>
            <a href={`tel:${r.telefono.replace(/\s/g, "")}`} className="inline-flex min-h-target items-center gap-2 rounded-md px-2 type-label text-primary tabular-nums hover:bg-surface-hover">
              <Phone size={20} aria-hidden />
              {r.telefono}
            </a>
          </li>
        ))}
      </ul>
      <p className="type-label">¿El residente autoriza la entrada?</p>
      <ButtonGroup>
        <Button size="lg" onClick={() => onAutoriza(unidad)} block>
          Sí, autoriza
        </Button>
        <Button size="lg" variant="secondary" onClick={onNiega} block>
          No autoriza o no contesta
        </Button>
        <Button variant="ghost" onClick={onVolver} block>
          Volver a buscar
        </Button>
      </ButtonGroup>
    </Panel>
    </>
  );
}

/** Registros del turno que se pueden corregir: entradas y salidas, los más recientes primero. */
const corregiblesDe = (eventos: Evento[]) => eventos.filter((e) => e.tipo === "entrada" || e.tipo === "salida" || e.tipo === "residente").slice(0, 6);

/**
 * F5 (M10): corregir una entrada o salida mal registrada. El registro original no se borra:
 * la corrección queda como uno nuevo, con motivo obligatorio y a nombre del vigilante.
 */
function Corregir({ eventos, onGuardar, onCancelar }: { eventos: Evento[]; onGuardar: (desc: string, registro: Evento, motivo: string) => void; onCancelar: () => void }) {
  const corregibles = corregiblesDe(eventos);
  const [que, setQue] = useState<"anular" | "hora">("anular");
  const [err, setErr] = useState<{ registro?: string; hora?: string; motivo?: string }>({});
  return (
    <Panel title="Corregir un registro">
      <p className="type-body-sm text-text-secondary">El registro original no se borra. La corrección queda en la bitácora a tu nombre.</p>
      <form
        noValidate
        className="flex flex-col gap-6"
        onSubmit={(e) => {
          e.preventDefault();
          const d = new FormData(e.currentTarget);
          const t = (k: string) => String(d.get(k) ?? "").trim();
          const next = {
            registro: t("registro") ? undefined : "Elige el registro",
            hora: que === "hora" && !t("hora") ? "Escribe la hora correcta" : undefined,
            motivo: t("motivo").length >= 6 ? undefined : "Cuenta qué pasó",
          };
          setErr(next);
          const primero = (["registro", "hora", "motivo"] as const).find((k) => next[k]);
          if (primero) return (e.currentTarget.elements.namedItem(primero) as HTMLElement | null)?.focus();
          const r = corregibles.find((x) => x.id === t("registro"))!;
          onGuardar(que === "anular" ? `${textoEvento[r.tipo]} de ${r.quien.split(" | ")[0]} anulada` : `Hora de ${textoEvento[r.tipo].toLowerCase()} de ${r.quien.split(" | ")[0]} cambiada a las ${t("hora")}`, r, t("motivo"));
        }}
      >
        <Select label="Registro" name="registro" defaultValue="" error={err.registro} required>
          <option value="" disabled>
            Elige el registro
          </option>
          {corregibles.map((r) => (
            <option key={r.id} value={r.id}>
              {horaCorta(r.hora)} | {textoEvento[r.tipo]} | {r.quien.split(" | ")[0]} | {r.unidad}
            </option>
          ))}
        </Select>
        <Select label="Corrección" name="que" value={que} onChange={(e) => setQue(e.target.value as "anular" | "hora")}>
          <option value="anular">No pasó, se registró por error</option>
          <option value="hora">La hora es otra</option>
        </Select>
        {que === "hora" && <Field label="Hora correcta" name="hora" type="time" error={err.hora} required className="tablet:max-w-filter" />}
        <TextArea label="Motivo" name="motivo" rows={2} maxLength={300} error={err.motivo} required />
        <ButtonGroup>
          <Button type="submit" size="lg" block>
            Guardar corrección
          </Button>
          <Button variant="ghost" onClick={onCancelar} block>
            Cancelar
          </Button>
        </ButtonGroup>
      </form>
    </Panel>
  );
}

function Rapido({ unidad, visitante, sinCupo, onRegistrar, onCancelar }: { unidad: string; visitante?: string; sinCupo: boolean; onRegistrar: (nombre: string, apie: boolean, placa: string, horas: number) => void; onCancelar: () => void }) {
  const [error, setError] = useState<string>();
  return (
    <Panel title={`Registro rápido para ${unidad}`}>
      <form
        noValidate
        className="flex flex-col gap-6"
        onSubmit={(e) => {
          e.preventDefault();
          const d = new FormData(e.currentTarget);
          const nombre = String(d.get("nombre")).trim();
          if (!nombre) {
            setError("Escribe el nombre del visitante");
            (e.currentTarget.elements.namedItem("nombre") as HTMLElement).focus();
            return;
          }
          const placa = norm(String(d.get("placa") ?? ""));
          onRegistrar(nombre, sinCupo && Boolean(placa), placa, Number(d.get("duracion") ?? 4));
        }}
      >
        <Field label="Nombre del visitante" name="nombre" defaultValue={visitante} error={error} required autoFocus />
        <Field label="Placa" name="placa" autoCapitalize="characters" help={sinCupo ? "No hay cupo de visitantes. Si trae vehículo, entra a pie." : "Opcional"} />
        <Select label="Duración" name="duracion" defaultValue="4">
          {[1, 2, 4, 8, 12, 24].map((h) => (
            <option key={h} value={h}>
              {h === 1 ? "1 hora" : `${h} horas`}
            </option>
          ))}
        </Select>
        <ButtonGroup>
          <Button type="submit" size="lg" block>
            Registrar entrada
          </Button>
          <Button variant="ghost" onClick={onCancelar} block>
            Cancelar
          </Button>
        </ButtonGroup>
      </form>
    </Panel>
  );
}
