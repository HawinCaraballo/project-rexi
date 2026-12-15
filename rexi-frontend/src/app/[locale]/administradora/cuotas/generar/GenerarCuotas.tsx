"use client";

import { useEffect, useMemo, useState } from "react";
import { Link } from "@/i18n/navigation";
import { CheckCircle, PencilSimple } from "@phosphor-icons/react";
import { conjunto, cuotasDelMes, interesSimple, resumenCuenta, saldoPorCuota, unidades, residentePrincipal } from "@/data";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, Skeleton, type Column } from "@/components/ui/DataTable";
import { ErrorAccion, Progreso, ResultadoIncierto, TiempoAgotado } from "@/components/ui/Estados";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Field, MoneyField, Select, TextArea } from "@/components/ui/Field";
import { Steps } from "@/components/ui/Steps";
import { formatCOP } from "@/lib/format";
import { fechaConAnio, nombrePeriodo } from "@/lib/fechas";
import { Datum, Panel } from "@/app/_wireframes/Shell";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { USE_DEMO_DATA } from "@/lib/constants";
import { GenerarCuotasApi } from "./GenerarCuotasApi";

type Paso = "periodo" | "vista" | "borrador" | "enviando" | "enviada" | "anulada";
export type Fila = {
  /** Id de la unidad en la API; en la demo no hace falta. */
  id?: string;
  unidad: string;
  propietario: string;
  base: number;
  parqueadero: number;
  deposito: number;
  extraordinaria: number;
  interes: number;
  saldoAFavor: number;
  total: number;
  ajuste?: { total: number; motivo: string };
};

const PERIODOS = [
  { value: "2027-01", limite: "2027-01-15" },
  { value: "2026-12", limite: "2026-12-15" },
];
const CORTE = "2027-01-01T08:00:00-05:00";

/** Vista previa de Enero de 2027 con los datos de ejemplo: la cuota ordinaria de Diciembre más el interés de lo vencido. */
function vistaPrevia(): Fila[] {
  return unidades.map((u) => {
    const dic = cuotasDelMes.find((c) => c.unidadId === u.id)!;
    const interes = saldoPorCuota(u.id)
      .filter((d) => d.pendiente > 0)
      .reduce((s, d) => s + interesSimple(d.pendiente, d.cuota.fechaLimite, CORTE), 0);
    const saldoAFavor = resumenCuenta(u.id).saldoAFavor;
    const ordinaria = dic.valorBase + dic.valorParqueadero + dic.valorDeposito;
    return {
      unidad: u.id,
      propietario: residentePrincipal(u.id).nombre,
      base: dic.valorBase,
      parqueadero: dic.valorParqueadero,
      deposito: dic.valorDeposito,
      extraordinaria: 0,
      interes,
      saldoAFavor,
      total: ordinaria + interes - saldoAFavor,
    };
  });
}

export const pasos = ["Periodo", "Vista previa", "Generar", "Enviar recibos"];
const indice: Record<Paso, number> = { periodo: 0, vista: 1, borrador: 3, enviando: 3, enviada: 4, anulada: 2 };
export const PATH = "/administradora/cuotas/generar";
/** Supuesto del prototipo: en el escenario «Enviando recibos» el envío se ve detenido en este punto. */
const ENVIADOS_EJEMPLO = 16;

/** Paso inicial según el escenario, para ver cada estado sin recorrer todo el flujo. */
function pasoInicial(estado: string): Paso {
  if (estado === "enviando") return "enviando";
  if (estado === "sin-respuesta-enviar") return "borrador";
  if (estado === "error-accion" || estado === "sin-respuesta-generar" || estado === "presupuesto-cambiado") return "vista";
  return "periodo";
}

/** Con API (`NEXT_PUBLIC_API_URL`) la pantalla real; sin ella, la demo con sus escenarios. */
export function GenerarCuotas({ estado }: { estado: string }) {
  return USE_DEMO_DATA ? <GenerarCuotasDemo estado={estado} /> : <GenerarCuotasApi />;
}

function GenerarCuotasDemo({ estado }: { estado: string }) {
  const [paso, setPaso] = useState<Paso>(pasoInicial(estado));
  const [periodo, setPeriodo] = useState(PERIODOS[0].value);
  const [limite, setLimite] = useState(PERIODOS[0].limite);
  const [ajustes, setAjustes] = useState<Record<string, { total: number; motivo: string }>>({});
  const [editando, setEditando] = useState<Fila | null>(null);
  const [envio, setEnvio] = useState(false);
  const [anular, setAnular] = useState(false);
  // E1: con «Error al ejecutar», el primer intento de generar y el de enviar fallan.
  const [fallaGenerar, setFallaGenerar] = useState(estado === "error-accion");
  const [fallaEnviar, setFallaEnviar] = useState(estado === "error-accion");
  const [errorGenerar, setErrorGenerar] = useState(false);
  const [errorEnviar, setErrorEnviar] = useState(false);
  // E2: el servidor no respondió y no se sabe si se generó o se envió. No se ofrece reintento directo.
  const [incierto, setIncierto] = useState<"generar" | "enviar" | null>(null);
  // E3: avance del envío de recibos.
  const [enviados, setEnviados] = useState(estado === "enviando" ? ENVIADOS_EJEMPLO : 0);
  const [lento, setLento] = useState(estado === "enviando");
  const [cancelado, setCancelado] = useState<number | null>(null);

  const yaGenerado = periodo === "2026-12";
  /* Supuesto del wireframe: con el escenario «Unidad nueva», la última unidad se creó a mitad de mes y no tiene cuota de Diciembre. */
  const faltantes = useMemo(() => (yaGenerado && estado === "unidad-nueva" ? [unidades.at(-1)!.id] : []), [yaGenerado, estado]);
  const filas = useMemo(
    () =>
      (yaGenerado
        ? vistaPrevia()
            .filter((f) => faltantes.includes(f.unidad))
            .map((f) => ({ ...f, interes: 0, saldoAFavor: 0, total: f.base + f.parqueadero + f.deposito }))
        : vistaPrevia()
      ).map((f) => ({ ...f, ajuste: ajustes[f.unidad] })),
    [yaGenerado, faltantes, ajustes],
  );
  const totalConjunto = filas.reduce((s, f) => s + (f.ajuste?.total ?? f.total), 0);
  const conInteres = filas.filter((f) => f.interes > 0).length;
  const mes = nombrePeriodo(periodo).toLowerCase();
  const corto = conjunto.nombre.replace("Conjunto Residencial ", "");
  const total = filas.length;

  // Envío simulado: avanza solo y a los 10 s avisa que sigue enviándose. En el escenario «Enviando recibos» queda quieto.
  useEffect(() => {
    if (paso !== "enviando" || estado === "enviando") return;
    const avance = setInterval(() => setEnviados((n) => Math.min(n + 2, total)), 120);
    const aviso = setTimeout(() => setLento(true), 10_000);
    return () => {
      clearInterval(avance);
      clearTimeout(aviso);
    };
  }, [paso, estado, total]);
  useEffect(() => {
    if (paso === "enviando" && estado !== "enviando" && enviados >= total) {
      const fin = setTimeout(() => setPaso("enviada"), 300);
      return () => clearTimeout(fin);
    }
  }, [paso, estado, enviados, total]);

  function generar() {
    if (estado === "sin-respuesta-generar") return setIncierto("generar");
    if (fallaGenerar) {
      setFallaGenerar(false);
      return setErrorGenerar(true);
    }
    setErrorGenerar(false);
    setPaso("borrador");
  }

  function enviar() {
    if (estado === "sin-respuesta-enviar") {
      setEnvio(false);
      return setIncierto("enviar");
    }
    if (fallaEnviar) {
      setFallaEnviar(false);
      return setErrorEnviar(true);
    }
    setErrorEnviar(false);
    setEnvio(false);
    setCancelado(null);
    setEnviados(0);
    setLento(false);
    setPaso("enviando");
  }

  if (estado === "cargando") {
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando la estructura del conjunto</span>
        <div className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card">
          <Skeleton className="h-6 w-40" />
          <Skeleton className="h-11 w-full tablet:w-80" />
        </div>
        <DataTable caption="Vista previa" columns={columnas()} rows={[]} rowKey={(f) => f.unidad} loading />
      </div>
    );
  }
  if (estado === "error") {
    return <Banner tone="error" action={<ButtonLink href={PATH} size="sm" variant="secondary">Reintentar</ButtonLink>}>No se pudo cargar la estructura del conjunto. Revisa la conexión e intenta de nuevo.</Banner>;
  }
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar={PATH} />;
  if (estado === "vacio") {
    return (
      <Panel>
        <EmptyState title="Aún no hay unidades" description="Importa la estructura del conjunto para poder generar cuotas." action={<ButtonLink href="/administradora/estructura/importar" variant="secondary" size="sm">Importar estructura</ButtonLink>} />
      </Panel>
    );
  }
  if (estado === "bloqueado") {
    return (
      // Cada motivo lleva a donde se corrige: los coeficientes a Estructura y el presupuesto a Datos del conjunto.
      <Banner tone="error">
        <p className="font-medium">Aún no se pueden generar cuotas</p>
        <ul className="mt-1 flex list-disc flex-col gap-1 pl-4">
          <li>
            Los coeficientes suman 99,80 %. Deben quedar entre 99,99 % y 100,01 %.{" "}
            <Link href="/administradora/estructura?estado=descuadre" className="font-medium underline underline-offset-4">
              Revisar coeficientes
            </Link>
          </li>
          <li>
            Falta el presupuesto anual aprobado.{" "}
            <Link href="/administradora/conjuntos/datos" className="font-medium underline underline-offset-4">
              Definir presupuesto
            </Link>
          </li>
        </ul>
      </Banner>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <Steps steps={pasos} current={indice[paso]} label="Pasos para generar cuotas" />

      {paso === "periodo" ? (
        <Panel title="Periodo">
          {/* Mes, fecha límite y «Ver vista previa» en una fila desde tablet; en celular el botón va de último. */}
          <div className="flex flex-col gap-6 tablet:flex-row tablet:items-end">
            <Select
              label="Mes"
              className="w-full tablet:max-w-filter"
              value={periodo}
              onChange={(e) => {
                const p = PERIODOS.find((x) => x.value === e.target.value)!;
                setPeriodo(p.value);
                setLimite(p.limite);
              }}
            >
              {PERIODOS.map((p) => (
                <option key={p.value} value={p.value}>
                  {nombrePeriodo(p.value)}
                </option>
              ))}
            </Select>
            <Field label="Fecha límite de pago" type="date" value={limite} onChange={(e) => setLimite(e.target.value)} required className="w-full tablet:max-w-filter" />
            <div className="flex flex-col tablet:self-end">
              <Button onClick={() => setPaso("vista")} block>
                Ver vista previa
              </Button>
            </div>
          </div>
        </Panel>
      ) : (
        <Panel>
          <div className="flex flex-wrap items-end justify-between gap-4">
            <dl className="flex flex-wrap gap-x-8 gap-y-4">
              <Datum label="Periodo">{nombrePeriodo(periodo)}</Datum>
              <Datum label="Fecha límite">{fechaConAnio(limite)}</Datum>
            </dl>
            {paso === "vista" && (
              <Button variant="ghost" size="sm" onClick={() => setPaso("periodo")}>
                Cambiar periodo
              </Button>
            )}
          </div>
        </Panel>
      )}

      {paso === "vista" && (
        <>
          {/* Supuesto: el presupuesto cambió después de generar las cuotas anteriores; solo aplica de aquí en adelante. */}
          {estado === "presupuesto-cambiado" && (
            <Banner tone="warning">El presupuesto anual cambió a mitad de año. Esta vista previa usa el nuevo valor y las cuotas ya generadas no cambian.</Banner>
          )}
          {yaGenerado ? (
            <Banner tone="warning">
              {faltantes.length
                ? `${nombrePeriodo(periodo)} ya tiene cuotas para ${unidades.length - faltantes.length} de ${unidades.length} unidades. Solo se ${faltantes.length === 1 ? `genera la de ${faltantes[0]}` : `generan las ${faltantes.length} que faltan`}; no se duplica ninguna.`
                : `${nombrePeriodo(periodo)} ya tiene cuotas para las ${unidades.length} unidades. No falta ninguna.`}
            </Banner>
          ) : (
            <Panel>
              <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
                <Datum label="Total del conjunto" strong numeric>
                  {formatCOP(totalConjunto)}
                </Datum>
                <Datum label="Unidades" strong numeric>{filas.length}</Datum>
                <Datum label="Con interés de mora" strong numeric>{conInteres}</Datum>
                <Datum label="Ajustadas a mano" strong numeric>{Object.keys(ajustes).length}</Datum>
              </dl>
            </Panel>
          )}
          <DataTable
            caption={`Vista previa de ${mes}`}
            columns={columnas()}
            rows={filas}
            rowKey={(f) => f.unidad}
            actions={(f) => (
              <Button size="sm" variant="ghost" icon={PencilSimple} onClick={() => setEditando(f)}>
                Ajustar <span className="sr-only">{f.unidad}</span>
              </Button>
            )}
            empty={<EmptyState title="No falta ninguna unidad" description={`Todas las unidades ya tienen su cuota de ${mes}.`} />}
          />
          {errorGenerar && <ErrorAccion que="generar las cuotas" />}
          {incierto === "generar" ? (
            <ResultadoIncierto revisar={`el estado de cuenta de ${mes}`} href="/administradora/cuotas/estado-de-cuenta" etiqueta="Ver estado de cuenta" />
          ) : filas.length ? (
            <ActionBar note="Las cuotas quedan en borrador; los residentes aún no las ven.">
              <Button onClick={generar}>{yaGenerado ? `Generar ${filas.length === 1 ? "1 cuota" : `${filas.length} cuotas`}` : "Generar cuotas"}</Button>
            </ActionBar>
          ) : (
            <ActionBar>
              <Button onClick={() => setPaso("periodo")}>Elegir otro mes</Button>
              <ButtonLink href="/administradora/cuotas/estado-de-cuenta" variant="ghost">
                Ver estado de cuenta
              </ButtonLink>
            </ActionBar>
          )}
        </>
      )}

      {paso === "borrador" && (
        <>
          <Banner tone="info">
            Cuotas de {mes} generadas como borrador para {filas.length} unidades. Los residentes aún no las ven.
          </Banner>
          {cancelado !== null && (
            // Supuesto: cancelar detiene lo que falta; lo ya enviado no se devuelve.
            <Banner tone="warning">
              Envío cancelado: {cancelado} de {total} recibos alcanzaron a salir. Los demás siguen sin enviar.
            </Banner>
          )}
          <Panel title="Enviar recibos">
            <p className="type-body text-text-secondary">
              Cada unidad recibe su recibo en PDF y un aviso. Después de enviarlos, una cuota solo se corrige con una nota de ajuste.
            </p>
            {incierto === "enviar" ? (
              <ResultadoIncierto revisar="los recibos en el estado de cuenta" href="/administradora/cuotas/estado-de-cuenta" etiqueta="Ver estado de cuenta" />
            ) : (
            <ButtonGroup>
              <Button onClick={() => setEnvio(true)}>Enviar recibos</Button>
              <Button variant="ghost" onClick={() => setPaso("vista")}>
                Revisar y regenerar
              </Button>
              <Button variant="ghost" onClick={() => setAnular(true)}>
                Anular borrador
              </Button>
            </ButtonGroup>
            )}
          </Panel>
        </>
      )}

      {paso === "enviando" && (
        <Panel title="Enviando recibos">
          <Progreso texto="Recibos enviados" actual={enviados} total={total} />
          {lento && (
            <div className="flex flex-col gap-4 tablet:flex-row tablet:items-center tablet:justify-between">
              <p className="type-body-sm text-text-secondary">Sigue enviándose. Puedes salir de esta pantalla; te avisamos al terminar.</p>
              <Button
                variant="ghost"
                onClick={() => {
                  setCancelado(enviados);
                  setPaso("borrador");
                }}
              >
                Cancelar envío
              </Button>
            </div>
          )}
        </Panel>
      )}

      {paso === "enviada" && (
        <Panel>
          <div className="flex items-start gap-3">
            <CheckCircle size={32} aria-hidden className="shrink-0 text-secondary" />
            <div className="flex flex-col gap-1">
              <h2 className="type-title-3">Recibos enviados</h2>
              <p className="type-body text-text-secondary">
                {filas.length} unidades de {corto} recibieron el recibo de {mes}. Los recordatorios salen antes del vencimiento y el {fechaConAnio(limite)}.
              </p>
            </div>
          </div>
          <div>
            <ButtonLink href="/administradora/cuotas/comprobantes" variant="secondary" block>
              Ver comprobantes por validar
            </ButtonLink>
          </div>
        </Panel>
      )}

      {paso === "anulada" && (
        <Panel>
          <p className="type-body">El borrador de {mes} se anuló. No se envió nada a los residentes y queda en el historial.</p>
          <div>
            <Button variant="secondary" onClick={() => setPaso("vista")} block>
              Volver a generar
            </Button>
          </div>
        </Panel>
      )}

      <AjusteDialog
        fila={editando}
        onClose={() => setEditando(null)}
        onSave={(unidad, total, motivo) => {
          setAjustes((a) => ({ ...a, [unidad]: { total, motivo } }));
          setEditando(null);
        }}
      />

      <Dialog
        open={envio}
        onOpenChange={(o) => {
          setEnvio(o);
          if (!o) setErrorEnviar(false);
        }}
        title={`¿Enviar ${filas.length} recibos?`}
        description={`${corto}, ${mes}. Total ${formatCOP(totalConjunto)}. Los residentes reciben el recibo y el aviso ahora.`}
        footer={
          <>
            <Button onClick={enviar}>Enviar {filas.length} recibos</Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        {errorEnviar && <ErrorAccion que="enviar los recibos" />}
      </Dialog>

      <Dialog
        open={anular}
        onOpenChange={setAnular}
        title="¿Anular el borrador?"
        description={`Se anulan las ${filas.length} cuotas de ${mes}. No se ha enviado nada; puedes generarlas de nuevo.`}
        footer={
          <>
            <Button
              variant="danger"
              onClick={() => {
                setAnular(false);
                setPaso("anulada");
              }}
            >
              Anular borrador
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      />
    </div>
  );
}

export function columnas(): Column<Fila>[] {
  return [
    { key: "unidad", header: "Unidad", mobile: "title", render: (f) => f.unidad },
    { key: "propietario", header: "Propietario", mobile: "hidden", render: (f) => f.propietario },
    { key: "base", header: "Base", numeric: true, render: (f) => formatCOP(f.base) },
    { key: "parq", header: "Parqueadero", numeric: true, mobile: "hidden", render: (f) => formatCOP(f.parqueadero) },
    { key: "dep", header: "Depósito", numeric: true, mobile: "hidden", render: (f) => formatCOP(f.deposito) },
    { key: "extra", header: "Extraordinaria", numeric: true, mobile: "hidden", render: (f) => formatCOP(f.extraordinaria) },
    { key: "interes", header: "Interés de mora", numeric: true, render: (f) => formatCOP(f.interes) },
    { key: "favor", header: "Saldo a favor", numeric: true, render: (f) => (f.saldoAFavor ? `− ${formatCOP(f.saldoAFavor)}` : formatCOP(0)) },
    {
      key: "total",
      header: "Total",
      numeric: true,
      render: (f) =>
        f.ajuste ? (
          <span className="inline-flex flex-col items-end">
            <span className="font-medium">{formatCOP(f.ajuste.total)}</span>
            <span className="type-caption text-text-tertiary">Ajustada</span>
          </span>
        ) : (
          <span className="font-medium">{formatCOP(f.total)}</span>
        ),
    },
  ];
}

export function AjusteDialog({ fila, onClose, onSave }: { fila: Fila | null; onClose: () => void; onSave: (unidad: string, total: number, motivo: string) => void }) {
  const [errores, setErrores] = useState<{ total?: string; motivo?: string }>({});
  return (
    <Dialog
      footer={
        <>
        <Button type="submit" form="form-ajuste">Guardar ajuste</Button>
        <DialogClose asChild>
          <Button variant="ghost">Cancelar</Button>
        </DialogClose>
        </>
      }
      open={Boolean(fila)}
      onOpenChange={(o) => {
        if (!o) {
          setErrores({});
          onClose();
        }
      }}
      title={`Ajustar ${fila?.unidad ?? ""}`}
      description={fila ? `Calculado: ${formatCOP(fila.total)}. El ajuste y su motivo quedan en el historial.` : undefined}
    >
      {fila && (
        <form
          id="form-ajuste"
          noValidate
          className="flex flex-col gap-6"
          onSubmit={(e) => {
            e.preventDefault();
            const d = new FormData(e.currentTarget);
            const total = Number(String(d.get("total")).replace(/\D/g, ""));
            const motivo = String(d.get("motivo")).trim();
            const err = { total: total > 0 ? undefined : "Escribe el nuevo total", motivo: motivo ? undefined : "Escribe el motivo del ajuste" };
            setErrores(err);
            if (err.total || err.motivo) {
              (e.currentTarget.elements.namedItem(err.total ? "total" : "motivo") as HTMLElement)?.focus();
              return;
            }
            setErrores({});
            onSave(fila.unidad, total, motivo);
          }}
        >
          <MoneyField label="Nuevo total" name="total" defaultValue={String(fila.ajuste?.total ?? fila.total)} error={errores.total} required className="max-w-filter" />
          <TextArea label="Motivo" name="motivo" maxLength={200} defaultValue={fila.ajuste?.motivo} error={errores.motivo} required />
        </form>
      )}
    </Dialog>
  );
}
