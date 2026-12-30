"use client";

import { useRef, useState, type FormEvent } from "react";
import { useTranslations } from "next-intl";
import { Car, MagnifyingGlass, Package, PencilSimple, Phone, UsersThree } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { Combobox } from "@/components/ui/Combobox";
import { Skeleton } from "@/components/ui/DataTable";
import { Field, Select, TextArea } from "@/components/ui/Field";
import { GuardResult, type GuardOutcome } from "@/components/ui/GuardResult";
import { UndoToast } from "@/components/ui/UndoToast";
import { Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useGateLog, useGateRefresh, useGateSummary, useGateUndo, useGateUnit, useGateUnits } from "@/modules/gate/hooks/useGate";
import { horaCorta } from "@/lib/fechas";
import { textoEvento } from "./bitacora/datos";
import { aTipo } from "./bitacora/BitacoraApi";
import { useCaseta } from "@/modules/gate/offline/caseta";
import { buscarLocal, unidadLocal, visitaLocal } from "@/modules/gate/offline/local";
import { registrar, type Registrado } from "@/modules/gate/offline/registrar";
import { marcarSinConexion, vigilante } from "@/modules/gate/offline/sincronizar";
import { gateService } from "@/modules/gate/services/gateService";
import type { GateMatch, GateOutcome, GateSearch } from "@/modules/gate/types";
import type { ApiError } from "@/types/api";

const aFranja: Record<GateOutcome, GuardOutcome> = { authorized: "autorizado", onFoot: "a-pie", denied: "no-autorizado" };

type Vista =
  | { tipo: "inicio" }
  | { tipo: "resultado"; m: GateMatch }
  | { tipo: "varios"; lista: GateMatch[] }
  | { tipo: "nada"; buscado: string; sugerencias: string[] }
  | { tipo: "elegir-unidad"; visitante?: string }
  | { tipo: "llamar"; unidad: string; visitante?: string }
  | { tipo: "rapido"; unidad: string; etiqueta: string; visitante?: string }
  | { tipo: "denegado"; unidad: string; etiqueta: string; visitante?: string }
  | { tipo: "urgencia"; unidad: string; etiqueta: string; nombre?: string }
  | { tipo: "tiempo"; buscado: string }
  | { tipo: "corregir" }
  | { tipo: "verificar" };

/**
 * B1 Buscar contra la API (CU-1.05.01, .02, .04 a .08 y .12). El backend decide el resultado; aquí solo se muestra.
 * Sin conexión (CU-1.09.11) busca en la lista descargada y registra en el equipo.
 */
export function BuscarApi() {
  const listo = useRequireSession();
  const t = useTranslations("caseta");
  const { lista, cola, sinConexion, quitar } = useCaseta();
  const input = useRef<HTMLInputElement>(null);
  const [texto, setTexto] = useState("");
  const [vista, setVista] = useState<Vista>({ tipo: "inicio" });
  const [buscando, setBuscando] = useState(false);
  const [trabajando, setTrabajando] = useState(false);
  const [fallo, setFallo] = useState(false);
  const [aviso, setAviso] = useState<{ msg: string; evento?: string; localId?: string } | null>(null);
  const refrescar = useGateRefresh();
  const deshacer = useGateUndo();

  function hecho(msg: string, r?: Registrado) {
    // Los avisos siempre cierran con punto.
    if (r?.local) setAviso({ msg: `${msg}. ${t("savedHere")}.`, localId: r.deshacer ? r.localId : undefined });
    else setAviso({ msg: `${msg}.`, evento: r?.evento.id });
    setVista({ tipo: "inicio" });
    setTexto("");
    setFallo(false);
    refrescar();
    // Fila de carros: el campo queda limpio y con el foco para la siguiente placa.
    requestAnimationFrame(() => input.current?.focus());
  }

  function mostrar(r: GateSearch) {
    if (r.kind === "match") setVista({ tipo: "resultado", m: r.matches[0] });
    else if (r.kind === "many") setVista({ tipo: "varios", lista: r.matches });
    else if (r.kind === "unit") setVista({ tipo: "llamar", unidad: r.unitId! });
    else setVista({ tipo: "nada", buscado: r.query, sugerencias: r.suggestions });
  }

  const enLista = (q: string) => buscarLocal(q, lista, cola);

  function usarLista(q: string) {
    marcarSinConexion();
    mostrar(enLista(q));
  }

  async function buscar(q: string) {
    if (!q.replace(/[\s.-]/g, "")) return setVista({ tipo: "inicio" });
    if (sinConexion) return mostrar(enLista(q));
    setBuscando(true);
    try {
      mostrar(await gateService.search(q));
    } catch (e) {
      // Sin red se sigue de una con la lista; si el servidor tarda, el vigilante decide (CU-1.05.12).
      if ((e as ApiError).status === 0 && vigilante()) usarLista(q);
      else setVista({ tipo: "tiempo", buscado: q });
    } finally {
      setBuscando(false);
    }
  }

  async function accion<T>(f: () => Promise<T>, ok: (r: T) => void) {
    setTrabajando(true);
    try {
      ok(await f());
    } catch (e) {
      // 409: el estado cambió desde la búsqueda (otra caseta, el residente canceló): se muestra el resultado de nuevo.
      if ((e as ApiError).status === 409 && vista.tipo === "resultado") setVista({ tipo: "resultado", m: await gateService.match(vista.m.type, vista.m.id) });
      else setFallo(true);
    } finally {
      setTrabajando(false);
    }
  }

  const alternar = (m: GateMatch) =>
    accion(
      () =>
        registrar(
          { kind: m.type === "visit" ? (m.inside ? "visitExit" : "visitEntry") : m.type === "vehicle" ? (m.inside ? "vehicleExit" : "vehicleEntry") : "resident", refId: m.id, unitId: m.unitId ?? undefined, name: m.name, plate: m.type === "vehicle" ? m.name : undefined },
          (localId) => gateService.move(!m.inside, m.type, m.id, localId),
        ),
      (r) => hecho(`${m.inside ? "Salida" : "Entrada"} de ${m.name} registrada`, r),
    );

  const negar = (nombre: string | undefined, unidad: string | null, msg: string, nota?: string | null) =>
    accion(
      () => registrar({ kind: "denied", unitId: unidad ?? undefined, name: nombre, note: nota ?? undefined }, (localId) => gateService.deny({ name: nombre, unitId: unidad, note: nota, localId })),
      (r) => hecho(msg, r),
    );

  function onSubmit(e: FormEvent) {
    e.preventDefault();
    void buscar(texto);
  }

  const m = vista.tipo === "resultado" ? vista.m : null;

  return (
    <div className="flex flex-col gap-6">
      {fallo && <Banner tone="error">No se pudo registrar. Revisa tu conexión e intenta de nuevo.</Banner>}
      {!m && (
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
          <Button type="submit" size="lg" icon={MagnifyingGlass} block disabled={buscando} loading={buscando}>
            Buscar
          </Button>
          {/* Una corrección cambia un registro que ya está en la nube: espera a la conexión. */}
          {vista.tipo === "inicio" && !sinConexion && (
            <Button variant="ghost" icon={PencilSimple} onClick={() => setVista({ tipo: "corregir" })} className="self-start">
              Corregir un registro
            </Button>
          )}
        </form>
      )}

      {vista.tipo === "tiempo" && (
        <Banner
          tone="error"
          action={
            <span className="flex flex-wrap gap-2">
              {lista && vigilante() && (
                <Button size="sm" variant="secondary" onClick={() => usarLista(vista.buscado)}>
                  {t("useList")}
                </Button>
              )}
              <Button size="sm" variant="ghost" onClick={() => void buscar(vista.buscado)}>
                Reintentar
              </Button>
            </span>
          }
        >
          La búsqueda tardó más de lo normal.
        </Banner>
      )}

      {m && (
        <GuardResult
          fullscreen
          outcome={aFranja[m.outcome]}
          detail={m.detail}
          note={[m.note, sinConexion && t("registersHere")].filter(Boolean).join(". ") || undefined}
          actions={
            m.canEnter ? (
              <>
                <Button variant="inverse" size="lg" full autoFocus loading={trabajando} onClick={() => void alternar(m)}>
                  Registrar {m.inside ? "salida" : "entrada"}
                </Button>
                <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "inicio" })}>
                  Nueva búsqueda
                </Button>
              </>
            ) : m.canCall && m.unitId ? (
              <>
                <Button variant="inverse" size="lg" full autoFocus icon={Phone} onClick={() => setVista({ tipo: "llamar", unidad: m.unitId!, visitante: m.type === "visit" ? m.name : undefined })}>
                  Llamar a la unidad
                </Button>
                {/* Puede ser el mismo residente: nunca se le niega la entrada (regla A1). */}
                {m.claimsResident ? (
                  <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "verificar" })}>
                    Dice ser residente
                  </Button>
                ) : (
                  <Button variant="inverse-quiet" full loading={trabajando} onClick={() => void negar(m.name, m.unitId, `Entrada de ${m.name} negada. Quedó en la bitácora`, m.note)}>
                    Negar entrada
                  </Button>
                )}
              </>
            ) : (
              <>
                <Button variant="inverse" size="lg" full autoFocus loading={trabajando} onClick={() => void negar(m.name, m.unitId, `Entrada de ${m.name} negada. Quedó en la bitácora`, m.note)}>
                  Negar entrada
                </Button>
                {m.emergency && m.unitId ? (
                  <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "urgencia", unidad: m.unitId!, etiqueta: m.unit, nombre: m.name })}>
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

      {vista.tipo === "varios" && (
        <Panel title="Varias coincidencias">
          <ul className="flex flex-col gap-2">
            {vista.lista.map((x) => (
              <li key={x.id}>
                <Button variant="secondary" full className="justify-start" onClick={() => setVista({ tipo: "resultado", m: x })}>
                  {x.label}
                </Button>
              </li>
            ))}
          </ul>
        </Panel>
      )}

      {vista.tipo === "nada" && (
        <Panel title={`No se encontró ${vista.buscado}`}>
          {sinConexion && <p className="type-body-sm text-text-secondary">{t("onlyApproved")}</p>}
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
                      void buscar(s);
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

      {vista.tipo === "verificar" && sinConexion && (
        <VerificarSinConexion
          onCancelar={() => setVista({ tipo: "inicio" })}
          onRegistrar={(unidad, nombre) =>
            // Solo se ofrece sin conexión: si volvió mientras escribía, el registro sube con la cola.
            void accion(
              () => registrar({ kind: "resident", unitId: unidad, name: nombre }, () => Promise.reject({ status: 0 })),
              (r) => hecho(t("residentIn", { name: nombre }), r),
            )
          }
        />
      )}
      {vista.tipo === "verificar" && !sinConexion && (
        <Verificar
          listo={listo}
          onResidente={(x) => setVista({ tipo: "resultado", m: x })}
          onNoEsta={(u) => setVista({ tipo: "llamar", unidad: u })}
          onCancelar={() => setVista({ tipo: "inicio" })}
        />
      )}

      {vista.tipo === "corregir" && <CorregirApi listo={listo} onHecho={(desc) => hecho(`${desc}. Quedó en la bitácora como «Corrección»`)} onCancelar={() => setVista({ tipo: "inicio" })} />}

      {vista.tipo === "elegir-unidad" && (
        <ElegirUnidad listo={listo} onElegir={(u) => setVista({ tipo: "llamar", unidad: u, visitante: vista.visitante })} onCancelar={() => setVista({ tipo: "inicio" })} />
      )}

      {vista.tipo === "llamar" && (
        <Llamar
          listo={listo}
          unidad={vista.unidad}
          onVisita={(id) => {
            const x = sinConexion ? visitaLocal(id, lista, cola) : null;
            if (x) return setVista({ tipo: "resultado", m: x });
            void gateService.match("visit", id).then((x) => setVista({ tipo: "resultado", m: x }), () => setFallo(true));
          }}
          onAutoriza={(etiqueta, bloqueada) =>
            setVista({ tipo: bloqueada ? "denegado" : "rapido", unidad: vista.unidad, etiqueta, visitante: vista.visitante })
          }
          onNiega={() => void negar(vista.visitante, vista.unidad, "Entrada negada. Quedó en la bitácora", "La unidad no autorizó o no contestó")}
          onVolver={() => setVista({ tipo: "inicio" })}
          trabajando={trabajando}
        />
      )}

      {/* CU-1.09.06: con los visitantes bloqueados por mora, la llamada no basta; solo urgencias. */}
      {vista.tipo === "denegado" && (
        <GuardResult
          fullscreen
          outcome="no-autorizado"
          detail={`Visita a ${vista.etiqueta}`}
          note="Comunicarse con la administración"
          actions={
            <>
              <Button
                variant="inverse"
                size="lg"
                full
                autoFocus
                loading={trabajando}
                onClick={() => void negar(vista.visitante, vista.unidad, `Entrada${vista.visitante ? ` de ${vista.visitante}` : ""} negada. Quedó en la bitácora`, "Comunicarse con la administración")}
              >
                Negar entrada
              </Button>
              <Button variant="inverse-quiet" full onClick={() => setVista({ tipo: "urgencia", unidad: vista.unidad, etiqueta: vista.etiqueta, nombre: vista.visitante })}>
                Es una urgencia
              </Button>
            </>
          }
        />
      )}

      {vista.tipo === "urgencia" && (
        <Urgencia
          nombre={vista.nombre}
          etiqueta={vista.etiqueta}
          trabajando={trabajando}
          onRegistrar={(motivo) =>
            void accion(
              () => registrar({ kind: "emergency", unitId: vista.unidad, name: vista.nombre, note: motivo }, (localId) => gateService.emergency({ unitId: vista.unidad, name: vista.nombre, reason: motivo, localId })),
              (ev) =>
                hecho(
                  `Entrada por urgencia (${motivo.toLowerCase()})${vista.nombre ? ` de ${vista.nombre}` : ""} a ${vista.etiqueta}. Quedó en la bitácora y se avisó a la administración`,
                  ev,
                ),
            )
          }
          onCancelar={() => setVista({ tipo: "inicio" })}
        />
      )}

      {vista.tipo === "rapido" && (
        <Rapido
          etiqueta={vista.etiqueta}
          visitante={vista.visitante}
          listo={listo}
          trabajando={trabajando}
          onRegistrar={(nombre, placa, horas, apie) =>
            void accion(
              () =>
                registrar({ kind: "quick", unitId: vista.unidad, name: nombre, plate: placa || undefined, durationHours: horas }, (localId) =>
                  gateService.quick({ unitId: vista.unidad, visitorName: nombre, plate: placa || undefined, durationHours: horas, localId }),
                ),
              (ev) => hecho(`Entrada de ${nombre}${apie ? " a pie" : ""} registrada, autorizada por llamada`, ev),
            )
          }
          onCancelar={() => setVista({ tipo: "inicio" })}
        />
      )}

      <UndoToast
        duracion={10000}
        open={Boolean(aviso)}
        message={aviso?.msg ?? ""}
        onClose={() => setAviso(null)}
        onUndo={
          aviso?.evento || aviso?.localId
            ? () => {
                if (aviso.localId) quitar([aviso.localId]);
                else deshacer.mutate(aviso.evento!);
                setAviso(null);
              }
            : undefined
        }
      />
    </div>
  );
}

/** CU-1.05.03: se elige la unidad y se compara el documento con los de la unidad; si no está, se llama a la unidad. */
function Verificar({
  listo,
  onResidente,
  onNoEsta,
  onCancelar,
}: {
  listo: boolean;
  onResidente: (m: GateMatch) => void;
  onNoEsta: (u: string) => void;
  onCancelar: () => void;
}) {
  const unidades = useGateUnits(listo);
  const [u, setU] = useState<string | null>(null);
  const [doc, setDoc] = useState("");
  const [error, setError] = useState<string>();
  const [errorUnidad, setErrorUnidad] = useState<string>();
  const [verificando, setVerificando] = useState(false);
  const [fallo, setFallo] = useState(false);
  const docRef = useRef<HTMLInputElement>(null);

  async function verificar() {
    if (!u) return setErrorUnidad("Elige la unidad");
    setErrorUnidad(undefined);
    if (doc.replace(/\D/g, "").length < 6) {
      setError("Escribe el documento completo, solo números");
      return docRef.current?.focus();
    }
    setError(undefined);
    setVerificando(true);
    setFallo(false);
    try {
      const r = await gateService.verify(u, doc);
      if (r.found && r.match) onResidente(r.match);
      else onNoEsta(u);
    } catch {
      setFallo(true);
    } finally {
      setVerificando(false);
    }
  }

  return (
    <Panel title="Verificar residente">
      <p className="type-body-sm text-text-secondary">Al residente nunca se le niega la entrada. Compara su documento con los de la unidad.</p>
      {fallo && <Banner tone="error" live>No se pudo verificar. Revisa la conexión e intenta de nuevo.</Banner>}
      <Combobox label="Unidad" options={(unidades.data ?? []).map((x) => ({ value: x.id, label: x.label }))} value={u} onChange={setU} error={errorUnidad} required />
      <Field ref={docRef} label="Documento" inputMode="numeric" value={doc} onChange={(e) => setDoc(e.target.value)} error={error} required />
      <ButtonGroup>
        <Button size="lg" block loading={verificando} onClick={() => void verificar()}>
          Verificar
        </Button>
        <Button variant="ghost" onClick={onCancelar} block>
          Cancelar
        </Button>
      </ButtonGroup>
    </Panel>
  );
}

/** Sin conexión no se compara con los documentos guardados: lo verifica el vigilante y queda el registro (el residente nunca queda afuera). */
function VerificarSinConexion({ onRegistrar, onCancelar }: { onRegistrar: (unidad: string, nombre: string) => void; onCancelar: () => void }) {
  const t = useTranslations("caseta");
  const unidades = useGateUnits(true);
  const [u, setU] = useState<string | null>(null);
  const [nombre, setNombre] = useState("");
  const [error, setError] = useState<{ unidad?: string; nombre?: string }>({});
  const nombreRef = useRef<HTMLInputElement>(null);
  return (
    <Panel title="Verificar residente">
      <p className="type-body-sm text-text-secondary">{t("verifyHint")}</p>
      <Combobox label={t("unit")} options={(unidades.data ?? []).map((x) => ({ value: x.id, label: x.label }))} value={u} onChange={setU} error={error.unidad} required />
      <Field ref={nombreRef} label={t("name")} value={nombre} onChange={(e) => setNombre(e.target.value)} error={error.nombre} maxLength={80} required />
      <ButtonGroup>
        <Button
          size="lg"
          block
          onClick={() => {
            const n = nombre.trim();
            setError({ unidad: u ? undefined : t("unitError"), nombre: n ? undefined : t("nameError") });
            if (u && n) onRegistrar(u, n);
            else if (u) nombreRef.current?.focus();
          }}
        >
          {t("verified")}
        </Button>
        <Button variant="ghost" onClick={onCancelar} block>
          {t("cancel")}
        </Button>
      </ButtonGroup>
    </Panel>
  );
}

function ElegirUnidad({ listo, onElegir, onCancelar }: { listo: boolean; onElegir: (u: string) => void; onCancelar: () => void }) {
  const unidades = useGateUnits(listo);
  const [u, setU] = useState<string | null>(null);
  return (
    <Panel title="¿A qué unidad va?">
      <Combobox label="Unidad" options={(unidades.data ?? []).map((x) => ({ value: x.id, label: x.label }))} value={u} onChange={setU} />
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

function Llamar({
  listo,
  unidad,
  onVisita,
  onAutoriza,
  onNiega,
  onVolver,
  trabajando,
}: {
  listo: boolean;
  unidad: string;
  onVisita: (id: string) => void;
  onAutoriza: (etiqueta: string, bloqueada: boolean) => void;
  onNiega: () => void;
  onVolver: () => void;
  trabajando: boolean;
}) {
  const t = useTranslations("caseta");
  const { lista, cola, sinConexion } = useCaseta();
  const q = useGateUnit(listo && !sinConexion, unidad);
  const u = sinConexion ? unidadLocal(unidad, lista, cola) : q.data;
  if (q.isError && !u)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No pudimos cargar la unidad. Revisa tu conexión e intenta de nuevo.
      </Banner>
    );
  if (!u)
    return (
      <div aria-busy="true" className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card">
        <span className="sr-only">Cargando la unidad</span>
        <Skeleton className="h-6 w-40" />
        <Skeleton className="h-12 w-full" />
      </div>
    );
  return (
    <>
      {u.expected.length > 0 && (
        <Panel title={`Esperadas hoy en ${u.label}`}>
          <ul className="flex flex-col gap-2">
            {u.expected.map((v) => (
              <li key={v.id}>
                <Button variant="secondary" full className="justify-start" onClick={() => onVisita(v.id)}>
                  {v.name} | {v.window}
                </Button>
              </li>
            ))}
          </ul>
        </Panel>
      )}
      <Panel title={`Llamar a ${u.label}`}>
        {sinConexion && <p className="type-body">{t("noPhones")}</p>}
        {u.residents.length > 0 && <ul className="flex flex-col gap-2">
          {u.residents.map((r) => (
            <li key={`${r.name}-${r.role}`} className="flex items-center justify-between gap-4 border-b-2 border-divider pb-2 last:border-0">
              <span className="flex flex-col">
                <span className="type-body">{r.name}</span>
                <span className="type-caption text-text-tertiary">{r.role}</span>
              </span>
              {r.phone ? (
                <a href={`tel:${r.phone.replace(/\s/g, "")}`} className="inline-flex min-h-target items-center gap-2 rounded-md px-2 type-label text-primary tabular-nums hover:bg-surface-hover">
                  <Phone size={20} aria-hidden />
                  {r.phone}
                </a>
              ) : (
                <span className="type-body-sm text-text-secondary">Sin teléfono</span>
              )}
            </li>
          ))}
        </ul>}
        <p className="type-label">¿El residente autoriza la entrada?</p>
        <ButtonGroup>
          <Button size="lg" onClick={() => onAutoriza(u.label, u.visitorsBlocked)} block>
            Sí, autoriza
          </Button>
          <Button size="lg" variant="secondary" loading={trabajando} onClick={onNiega} block>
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

function Rapido({
  etiqueta,
  visitante,
  listo,
  trabajando,
  onRegistrar,
  onCancelar,
}: {
  etiqueta: string;
  visitante?: string;
  listo: boolean;
  trabajando: boolean;
  onRegistrar: (nombre: string, placa: string, horas: number, apie: boolean) => void;
  onCancelar: () => void;
}) {
  const resumen = useGateSummary(listo);
  // Sin conexión no se sabe el cupo.
  const sinConexion = useCaseta((s) => s.sinConexion);
  const sinCupo = resumen.data && !sinConexion ? resumen.data.parkingUsed >= resumen.data.parkingTotal : false;
  const [error, setError] = useState<string>();
  return (
    <Panel title={`Registro rápido para ${etiqueta}`}>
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
          const placa = String(d.get("placa") ?? "").replace(/[\s.-]/g, "").toUpperCase();
          onRegistrar(nombre, placa, Number(d.get("duracion") ?? 4), sinCupo && Boolean(placa));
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
          <Button type="submit" size="lg" loading={trabajando} block>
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

/**
 * CU-1.05.10: corregir una entrada o salida. El registro original no se borra: la corrección queda como uno nuevo,
 * con motivo obligatorio y a nombre del vigilante. Los errores de campo vienen de la API con los textos del prototipo.
 */
function CorregirApi({ listo, onHecho, onCancelar }: { listo: boolean; onHecho: (desc: string) => void; onCancelar: () => void }) {
  const log = useGateLog(listo);
  const corregibles = (log.data ?? []).filter((e) => !e.voided && ["entry", "exit", "resident"].includes(e.kind)).slice(0, 6);
  const [que, setQue] = useState<"void" | "time">("void");
  const [err, setErr] = useState<{ registro?: string; hora?: string; motivo?: string }>({});
  const [enviando, setEnviando] = useState(false);
  const [fallo, setFallo] = useState(false);
  return (
    <Panel title="Corregir un registro">
      <p className="type-body-sm text-text-secondary">El registro original no se borra. La corrección queda en la bitácora a tu nombre.</p>
      {fallo && <Banner tone="error">No se pudo guardar la corrección. Revisa tu conexión e intenta de nuevo.</Banner>}
      <form
        noValidate
        className="flex flex-col gap-6"
        onSubmit={(e) => {
          e.preventDefault();
          const form = e.currentTarget;
          const d = new FormData(form);
          const t = (k: string) => String(d.get(k) ?? "").trim();
          const next = {
            registro: t("registro") ? undefined : "Elige el registro",
            hora: que === "time" && !t("hora") ? "Escribe la hora correcta" : undefined,
            motivo: t("motivo").length >= 6 ? undefined : "Cuenta qué pasó",
          };
          setErr(next);
          const primero = (["registro", "hora", "motivo"] as const).find((k) => next[k]);
          if (primero) return (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
          setEnviando(true);
          setFallo(false);
          gateService
            .correct({ eventId: t("registro"), kind: que, time: que === "time" ? t("hora") : undefined, reason: t("motivo") })
            .then(
              (ev) => onHecho(ev.note?.split(". Motivo: ")[0] ?? "Registro corregido"),
              (x: ApiError) => {
                setEnviando(false);
                const e2 = x.errors ?? {};
                const campo = (k: string) => Object.entries(e2).find(([n]) => n.toLowerCase() === k)?.[1]?.[0];
                if (campo("eventid") || campo("time") || campo("reason")) setErr({ registro: campo("eventid"), hora: campo("time"), motivo: campo("reason") });
                else if (x.status === 409) {
                  setErr({ registro: x.title });
                  void log.refetch();
                } else setFallo(true);
              },
            );
        }}
      >
        <Select label="Registro" name="registro" defaultValue="" error={err.registro} required>
          <option value="" disabled>
            Elige el registro
          </option>
          {corregibles.map((r) => (
            <option key={r.id} value={r.id}>
              {horaCorta(r.at)} | {textoEvento[aTipo[r.kind]]} | {r.who.split(" | ")[0]} | {r.unit}
            </option>
          ))}
        </Select>
        <Select label="Corrección" name="que" value={que} onChange={(e) => setQue(e.target.value as "void" | "time")}>
          <option value="void">No pasó, se registró por error</option>
          <option value="time">La hora es otra</option>
        </Select>
        {que === "time" && <Field label="Hora correcta" name="hora" type="time" error={err.hora} required className="tablet:max-w-filter" />}
        <TextArea label="Motivo" name="motivo" rows={2} maxLength={300} error={err.motivo} required />
        <ButtonGroup>
          <Button type="submit" size="lg" loading={enviando} block>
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

/** Lectura rápida del turno con la API: visitantes, cupos y encomiendas por entregar (con y sin unidad). */
export function ResumenTurnoApi() {
  const listo = useRequireSession();
  const sinConexion = useCaseta((s) => s.sinConexion);
  const q = useGateSummary(listo);
  // Son conteos de la nube: sin conexión quedan viejos con cada registro.
  if (sinConexion) return null;
  const datos = [
    { label: "Visitantes adentro", valor: q.data ? String(q.data.visitorsInside) : "–", icon: UsersThree },
    { label: "Cupos de visitantes", valor: q.data ? `${q.data.parkingUsed} de ${q.data.parkingTotal}` : "–", icon: Car },
    { label: "Encomiendas por entregar", valor: q.data ? String(q.data.parcelsPending) : "–", icon: Package },
  ];
  return (
    <dl aria-label="Ahora en el conjunto" aria-busy={!q.data} className="grid grid-cols-1 divide-y-2 divide-divider rounded-lg bg-surface shadow-card tablet:grid-cols-3 tablet:divide-x-2 tablet:divide-y-0">
      {datos.map((d) => {
        const Icono = d.icon;
        return (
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

const MOTIVOS = ["Salud", "Policía", "Bomberos", "Otra urgencia"];

/** F9a: con «Bloquear visitantes por mora» activa, las urgencias entran siempre, con motivo. */
function Urgencia({
  nombre,
  etiqueta,
  trabajando,
  onRegistrar,
  onCancelar,
}: {
  nombre?: string;
  etiqueta: string;
  trabajando: boolean;
  onRegistrar: (motivo: string) => void;
  onCancelar: () => void;
}) {
  const [error, setError] = useState<string>();
  return (
    <Panel title={`Entrada por urgencia a ${etiqueta}`}>
      <p className="type-body-sm text-text-secondary">El bloqueo por mora no aplica a las urgencias. Queda en la bitácora a tu nombre y se le avisa a la administración.</p>
      <form
        noValidate
        className="flex flex-col gap-6"
        onSubmit={(e: FormEvent<HTMLFormElement>) => {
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
          {MOTIVOS.map((m) => (
            <option key={m} value={m}>
              {m}
            </option>
          ))}
        </Select>
        <ButtonGroup>
          <Button type="submit" size="lg" loading={trabajando} block>
            {nombre ? `Registrar entrada de ${nombre}` : "Registrar entrada"}
          </Button>
          <Button variant="ghost" onClick={onCancelar} block>
            Cancelar
          </Button>
        </ButtonGroup>
      </form>
    </Panel>
  );
}
