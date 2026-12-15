"use client";

import { useEffect, useMemo, useState } from "react";
import { Link, useRouter } from "@/i18n/navigation";
import { CheckCircle, PencilSimple } from "@phosphor-icons/react";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, Skeleton } from "@/components/ui/DataTable";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { ErrorAccion, Progreso, ResultadoIncierto } from "@/components/ui/Estados";
import { Field, Select } from "@/components/ui/Field";
import { Steps } from "@/components/ui/Steps";
import { formatCOP } from "@/lib/format";
import { fechaConAnio, nombrePeriodo } from "@/lib/fechas";
import { Datum, Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId, useComplex } from "@/modules/residential/hooks/useResidential";
import { unitLabel } from "@/modules/residential/types";
import { useCancelDispatch, useFeePreview, useFeeRequirements, useFees, useGenerateFees, useReceiptDispatch, useSendReceipts, useVoidFeeDraft } from "@/modules/finance/hooks/useFees";
import { FEES_BLOCKED, type FeeFix, type FeeRequirement } from "@/modules/finance/types";
import type { ApiError } from "@/types/api";
import { AjusteDialog, columnas, pasos, type Fila } from "./GenerarCuotas";

type Paso = "periodo" | "vista" | "borrador" | "enviando" | "enviada" | "anulada";
const indice: Record<Paso, number> = { periodo: 0, vista: 1, borrador: 3, enviando: 3, enviada: 4, anulada: 2 };

/** Dónde se corrige cada requisito que falta (`fix` de la API). */
const correccion: Record<FeeFix, { href: string; etiqueta: string }> = {
  estructura: { href: "/administradora/estructura", etiqueta: "Revisar estructura" },
  "datos-del-conjunto": { href: "/administradora/conjuntos/datos", etiqueta: "Completar datos del conjunto" },
  importar: { href: "/administradora/estructura/importar", etiqueta: "Importar estructura" },
};

/** Mes actual y el siguiente, como «yyyy-MM». */
function periodos(): string[] {
  const hoy = new Date();
  return [0, 1].map((n) => {
    const d = new Date(hoy.getFullYear(), hoy.getMonth() + n, 1);
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}`;
  });
}

type ErrorCuotas = ApiError & { code?: string; reasons?: FeeRequirement[] };

function Bloqueado({ motivos }: { motivos: FeeRequirement[] }) {
  return (
    <Banner tone="error">
      <p className="font-medium">Aún no se pueden generar cuotas</p>
      <ul className="mt-1 flex list-disc flex-col gap-1 pl-4">
        {motivos.map((m) => (
          <li key={m.code}>
            {m.message}{" "}
            <Link href={correccion[m.fix]?.href ?? "/administradora/estructura"} className="font-medium underline underline-offset-4">
              {correccion[m.fix]?.etiqueta ?? "Revisar"}
            </Link>
          </li>
        ))}
      </ul>
    </Banner>
  );
}

/** A5 Generar cuotas contra la API: requisitos, vista previa, generar el borrador y anularlo. */
export function GenerarCuotasApi() {
  const router = useRouter();
  const listo = useRequireSession();
  const activo = useActiveComplexId();
  const id = listo ? activo.id : null;
  const opciones = useMemo(() => periodos(), []);
  const [paso, setPaso] = useState<Paso>("periodo");
  const [periodo, setPeriodo] = useState(opciones[1]);
  const [limite, setLimite] = useState("");
  const [ajustes, setAjustes] = useState<Record<string, { total: number; motivo: string }>>({});
  const [editando, setEditando] = useState<Fila | null>(null);
  const [anular, setAnular] = useState(false);
  const [envio, setEnvio] = useState(false);
  // A los 10 s de envío se avisa que sigue y aparece «Cancelar envío».
  const [lento, setLento] = useState(false);
  const [cancelado, setCancelado] = useState<{ enviados: number; total: number } | null>(null);

  const req = useFeeRequirements(id);
  const vista = useFeePreview(id, periodo, limite, paso === "vista");
  const cuotas = useFees(id, periodo, paso === "borrador");
  const generar = useGenerateFees(id ?? "");
  const anulacion = useVoidFeeDraft(id ?? "");
  const conjunto = useComplex(id);
  const envios = useReceiptDispatch(id, periodo, paso === "enviando");
  const enviar = useSendReceipts(id ?? "");
  const cancelar = useCancelDispatch(id ?? "");
  const avance = envios.data;

  // Avance del envío: aviso a los 10 s y paso a «Recibos enviados» al terminar.
  useEffect(() => {
    if (paso !== "enviando") return;
    const aviso = setTimeout(() => setLento(true), 10_000);
    return () => clearTimeout(aviso);
  }, [paso]);
  useEffect(() => {
    if (paso === "enviando" && avance?.status === "completed") {
      const fin = setTimeout(() => setPaso("enviada"), 300);
      return () => clearTimeout(fin);
    }
  }, [paso, avance?.status]);

  // Sin conjuntos todavía: a «Mis conjuntos», donde se crea el primero.
  useEffect(() => {
    if (listo && !activo.loading && !activo.id) router.replace("/administradora/conjuntos");
  }, [listo, activo.loading, activo.id, router]);

  const p = vista.data;
  const filas: Fila[] = useMemo(
    () =>
      (p?.rows ?? []).map((r) => {
        const unidad = unitLabel(r);
        return {
          id: r.unitId,
          unidad,
          propietario: "",
          base: r.base,
          parqueadero: r.parking,
          deposito: r.storage,
          extraordinaria: r.extraordinary,
          interes: r.lateInterest,
          saldoAFavor: r.creditApplied,
          total: r.total,
          ajuste: ajustes[unidad],
        };
      }),
    [p, ajustes],
  );
  const borradores = (cuotas.data ?? []).filter((c) => c.status === "draft");
  const totalConjunto = filas.reduce((s, f) => s + (f.ajuste?.total ?? f.total), 0);
  const mes = nombrePeriodo(periodo).toLowerCase();
  const corto = (conjunto.data?.name ?? "").replace("Conjunto Residencial ", "");
  const totalBorrador = borradores.reduce((s, c) => s + c.total, 0);
  const errorEnviar = enviar.error as ErrorCuotas | null;
  // La API no trae el propietario en la vista previa: la columna se omite.
  const cols = columnas().filter((c) => c.key !== "propietario");

  if (!listo || activo.loading || req.isPending) {
    return (
      <div aria-busy="true" className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-6 w-40" />
        <Skeleton className="h-11 w-full tablet:w-80" />
      </div>
    );
  }
  if (req.isError) {
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => req.refetch()}>Reintentar</Button>}>
        No se pudo revisar si el conjunto está listo para generar cuotas. Revisa la conexión e intenta de nuevo.
      </Banner>
    );
  }
  if (!req.data.ready) return <Bloqueado motivos={req.data.reasons} />;

  const errorVista = vista.error as ErrorCuotas | null;
  const errorGenerar = generar.error as ErrorCuotas | null;

  function onGenerar() {
    generar.mutate(
      {
        period: periodo,
        dueDate: limite || undefined,
        adjustments: filas.filter((f) => f.ajuste && f.id).map((f) => ({ unitId: f.id!, total: f.ajuste!.total, reason: f.ajuste!.motivo })),
      },
      { onSuccess: () => setPaso("borrador") },
    );
  }

  function onEnviar() {
    enviar.mutate(periodo, {
      onSuccess: (d) => {
        setEnvio(false);
        setCancelado(null);
        setLento(false);
        setPaso(d.status === "completed" ? "enviada" : "enviando");
      },
      // Sin respuesta: no se sabe si salió. Se cierra el diálogo y se manda a revisar.
      onError: (e) => {
        if ((e as unknown as ErrorCuotas).status === 0) setEnvio(false);
      },
    });
  }

  function onCancelar() {
    cancelar.mutate(periodo, {
      onSuccess: (d) => {
        setCancelado({ enviados: d.sent, total: d.total });
        setPaso("borrador");
      },
    });
  }

  function regenerar() {
    anulacion.mutate(periodo, {
      onSuccess: () => {
        setAjustes({});
        setPaso("vista");
      },
    });
  }

  return (
    <div className="flex flex-col gap-6">
      <Steps steps={pasos} current={indice[paso]} label="Pasos para generar cuotas" />

      {paso === "periodo" ? (
        <Panel title="Periodo">
          <div className="flex flex-col gap-6 tablet:flex-row tablet:items-end">
            <Select label="Mes" className="w-full tablet:max-w-filter" value={periodo} onChange={(e) => setPeriodo(e.target.value)}>
              {opciones.map((o) => (
                <option key={o} value={o}>
                  {nombrePeriodo(o)}
                </option>
              ))}
            </Select>
            <Field
              label="Fecha límite de pago"
              type="date"
              value={limite}
              onChange={(e) => setLimite(e.target.value)}
              help="Si la dejas vacía, se usa el día de pago del conjunto."
              className="w-full tablet:max-w-filter"
            />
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
              {p && <Datum label="Fecha límite">{fechaConAnio(p.dueDate)}</Datum>}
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
          {errorVista?.code === FEES_BLOCKED ? (
            <Bloqueado motivos={errorVista.reasons ?? []} />
          ) : errorVista ? (
            <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => vista.refetch()}>Reintentar</Button>}>
              No se pudo calcular la vista previa. Revisa la conexión e intenta de nuevo.
            </Banner>
          ) : (
            <>
              {p && p.alreadyGenerated > 0 ? (
                <Banner tone="warning">
                  {p.rows.length
                    ? `${nombrePeriodo(periodo)} ya tiene cuotas para ${p.alreadyGenerated} de ${p.unitsInComplex} unidades. Solo se ${p.rows.length === 1 ? "genera la que falta" : `generan las ${p.rows.length} que faltan`}; no se duplica ninguna.`
                    : `${nombrePeriodo(periodo)} ya tiene cuotas para las ${p.unitsInComplex} unidades. No falta ninguna.`}
                </Banner>
              ) : (
                p && (
                  <Panel>
                    <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
                      <Datum label="Total del conjunto" strong numeric>
                        {formatCOP(totalConjunto)}
                      </Datum>
                      <Datum label="Unidades" strong numeric>{filas.length}</Datum>
                      <Datum label="Con interés de mora" strong numeric>{p.withLateInterest}</Datum>
                      <Datum label="Ajustadas a mano" strong numeric>{Object.keys(ajustes).length}</Datum>
                    </dl>
                  </Panel>
                )
              )}
              <DataTable
                caption={`Vista previa de ${mes}`}
                columns={cols}
                rows={filas}
                rowKey={(f) => f.unidad}
                loading={vista.isPending}
                actions={(f) => (
                  <Button size="sm" variant="ghost" icon={PencilSimple} onClick={() => setEditando(f)}>
                    Ajustar <span className="sr-only">{f.unidad}</span>
                  </Button>
                )}
                empty={<EmptyState title="No falta ninguna unidad" description={`Todas las unidades ya tienen su cuota de ${mes}.`} />}
              />
              {errorGenerar?.status === 0 ? (
                // Sin respuesta: no se sabe si se generó. Se revisa antes de repetir.
                <ResultadoIncierto revisar={`el estado de cuenta de ${mes}`} href="/administradora/cuotas/estado-de-cuenta" etiqueta="Ver estado de cuenta" />
              ) : (
                <>
                  {errorGenerar?.code === FEES_BLOCKED ? <Bloqueado motivos={errorGenerar.reasons ?? []} /> : errorGenerar && <ErrorAccion que="generar las cuotas" />}
                  {p && filas.length > 0 ? (
                    <ActionBar note="Las cuotas quedan en borrador; los residentes aún no las ven.">
                      <Button onClick={onGenerar} loading={generar.isPending}>
                        {p.alreadyGenerated > 0 ? `Generar ${filas.length === 1 ? "1 cuota" : `${filas.length} cuotas`}` : "Generar cuotas"}
                      </Button>
                    </ActionBar>
                  ) : (
                    p && (
                      <ActionBar>
                        {p.existingStatus === "draft" ? (
                          <Button onClick={() => setPaso("borrador")}>Ver borrador</Button>
                        ) : (
                          <Button onClick={() => setPaso("periodo")}>Elegir otro mes</Button>
                        )}
                        <ButtonLink href="/administradora/cuotas/estado-de-cuenta" variant="ghost">
                          Ver estado de cuenta
                        </ButtonLink>
                      </ActionBar>
                    )
                  )}
                </>
              )}
            </>
          )}
        </>
      )}

      {paso === "borrador" && (
        <>
          {cuotas.isPending ? (
            <Skeleton className="h-12 w-full" />
          ) : (
            <Banner tone="info">
              Cuotas de {mes} en borrador para {borradores.length} {borradores.length === 1 ? "unidad" : "unidades"}, por {formatCOP(totalBorrador)}. Los residentes aún no las ven.
            </Banner>
          )}
          {cancelado && (
            // Supuesto (E02): cancelar detiene lo que falta; lo ya enviado no se devuelve.
            <Banner tone="warning">
              Envío cancelado: {cancelado.enviados} de {cancelado.total} recibos alcanzaron a salir. Los demás siguen sin enviar.
            </Banner>
          )}
          {anulacion.isError && <ErrorAccion que="anular el borrador" />}
          <Panel title="Enviar recibos">
            <p className="type-body text-text-secondary">
              Cada unidad recibe su recibo en PDF y un aviso. Después de enviarlos, una cuota solo se corrige con una nota de ajuste.
            </p>
            {errorEnviar?.status === 0 ? (
              <ResultadoIncierto revisar="los recibos en el estado de cuenta" href="/administradora/cuotas/estado-de-cuenta" etiqueta="Ver estado de cuenta" />
            ) : (
            <ButtonGroup>
              <Button onClick={() => (enviar.reset(), setEnvio(true))} disabled={!borradores.length}>
                Enviar recibos
              </Button>
              <Button variant="ghost" onClick={regenerar} loading={anulacion.isPending && !anular}>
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
          <Progreso texto="Recibos enviados" actual={avance?.sent ?? 0} total={avance?.total ?? borradores.length} />
          {cancelar.isError && <ErrorAccion que="cancelar el envío" />}
          {lento && (
            <div className="flex flex-col gap-4 tablet:flex-row tablet:items-center tablet:justify-between">
              <p className="type-body-sm text-text-secondary">Sigue enviándose. Puedes salir de esta pantalla; te avisamos al terminar.</p>
              <Button variant="ghost" onClick={onCancelar} loading={cancelar.isPending}>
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
                {avance?.sent ?? borradores.length} unidades de {corto} recibieron el recibo de {mes}. Los recordatorios salen antes del vencimiento y el{" "}
                {borradores[0] ? fechaConAnio(borradores[0].dueDate) : p ? fechaConAnio(p.dueDate) : ""}.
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
        onOpenChange={setEnvio}
        title={`¿Enviar ${borradores.length} recibos?`}
        description={`${corto}, ${mes}. Total ${formatCOP(totalBorrador)}. Los residentes reciben el recibo y el aviso ahora.`}
        footer={
          <>
            <Button onClick={onEnviar} loading={enviar.isPending}>
              Enviar {borradores.length} recibos
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        {errorEnviar && errorEnviar.status !== 0 && <ErrorAccion que="enviar los recibos" />}
      </Dialog>

      <Dialog
        open={anular}
        onOpenChange={setAnular}
        title="¿Anular el borrador?"
        description={`Se anulan las ${borradores.length} cuotas de ${mes}. No se ha enviado nada; puedes generarlas de nuevo.`}
        footer={
          <>
            <Button
              variant="danger"
              loading={anulacion.isPending}
              onClick={() =>
                anulacion.mutate(periodo, {
                  onSuccess: () => {
                    setAnular(false);
                    setAjustes({});
                    setPaso("anulada");
                  },
                })
              }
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
