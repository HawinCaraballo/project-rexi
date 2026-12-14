"use client";

import { Fragment, useState } from "react";
import { Warning } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox, Switch } from "@/components/ui/Choice";
import { Skeleton } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { ErrorAccion, TiempoAgotado } from "@/components/ui/Estados";
import { FieldNote, Select } from "@/components/ui/Field";
import { UndoToast } from "@/components/ui/UndoToast";
import { fechaCorta } from "@/lib/fechas";
import { Panel } from "@/app/_wireframes/Shell";
import { afectadas, categorias, reglasIniciales, type Interruptor, type Parametro, type Regla } from "./datos";

const unidadesTxt = (n: number) => (n === 1 ? "1 unidad" : `${n} unidades`);

/** Fecha desde la que aplica un bloqueo nuevo: hoy + días de aviso. */
function desde(dias: number) {
  const d = new Date("2026-12-11T10:00:00-05:00");
  d.setDate(d.getDate() + dias);
  return fechaCorta(d.toISOString());
}

export function Reglas({ estado }: { estado: string }) {
  const [reglas, setReglas] = useState<Regla[]>(reglasIniciales);
  const [abierta, setAbierta] = useState<Interruptor | null>(null);
  const [reglamento, setReglamento] = useState(false);
  const [autorizo, setAutorizo] = useState(false);
  const [errorReglamento, setErrorReglamento] = useState<string>();
  const [errorAutorizo, setErrorAutorizo] = useState<string>();
  const [trabajando, setTrabajando] = useState(false);
  const [cambioCuotas, setCambioCuotas] = useState<number | null>(null);
  // Aviso flotante: se ve aunque la regla cambiada esté al final de la página.
  const [aviso, setAviso] = useState<{ msg: string; deshacer?: () => void } | null>(null);
  // E1: con «Error al ejecutar», el primer cambio que se guarde falla. En un diálogo, el error va adentro y no se cierra;
  // en un cambio directo, va arriba de las reglas y el interruptor vuelve a como estaba.
  const [falla, setFalla] = useState(estado === "error-accion");
  const [errorDialogo, setErrorDialogo] = useState(false);
  const [errorDirecto, setErrorDirecto] = useState(false);
  const intentar = () => {
    if (!falla) return true;
    setFalla(false);
    return false;
  };

  const valor = (id: string) => (reglas.find((r) => r.id === id) as { valor: number }).valor;
  const cuotas = valor("cuotas-para-bloquear");
  const dias = valor("aviso-previo");
  const hoy = afectadas(cuotas);
  const moraActivas = reglas.filter((r): r is Interruptor => r.tipo === "interruptor" && Boolean(r.afectaMora) && r.activa);
  const notificar = (msg: string, deshacer?: () => void) => setAviso({ msg, deshacer });

  const poner = (id: string, cambios: Partial<Regla>) => setReglas((l) => l.map((r) => (r.id === id ? ({ ...r, ...cambios } as Regla) : r)));

  function cambiar(r: Interruptor, activa: boolean) {
    if (!activa) {
      if (!intentar()) return setErrorDirecto(true);
      setErrorDirecto(false);
      poner(r.id, { activa: false });
      // Al desactivar una regla de mora se dice cuántas unidades quedaron libres.
      const liberadas = r.afectaMora && hoy.length ? (r.efecto === "nota" ? ` Portería deja de ver la nota de ${unidadesTxt(hoy.length)}.` : ` Se desbloquearon ${unidadesTxt(hoy.length)} de inmediato.`) : r.efecto === "bloqueo" ? " Los bloqueos se levantaron de inmediato." : r.efecto === "nota" ? " Portería deja de ver la nota." : "";
      notificar(`${r.nombre}: Desactivada.${liberadas} Quedó en el historial.`);
      return;
    }
    if (r.riesgo === "alto" || r.afectaMora) {
      setErrorDialogo(false);
      setReglamento(false);
      setAutorizo(false);
      setErrorReglamento(undefined);
      setErrorAutorizo(undefined);
      setAbierta(r);
      return;
    }
    if (!intentar()) return setErrorDirecto(true);
    setErrorDirecto(false);
    poner(r.id, { activa: true });
    notificar(`${r.nombre}: Activada. Quedó en el historial.`, () => poner(r.id, { activa: false }));
  }

  function cambiarParametro(r: Parametro, n: number) {
    const antes = r.valor;
    // Cuotas para bloquear con reglas de mora activas: mismo diálogo de vista previa (F9a R7).
    if (r.id === "cuotas-para-bloquear" && moraActivas.length > 0) {
      setErrorDialogo(false);
      setCambioCuotas(n);
      return;
    }
    if (!intentar()) return setErrorDirecto(true);
    setErrorDirecto(false);
    poner(r.id, { valor: n });
    notificar(
      r.id === "cuotas-para-bloquear" ? `Cuotas vencidas para bloquear: ${r.unidad(n)}. Ninguna regla de mora está activa. Quedó en el historial.` : `${r.nombre}: ${r.unidad(n)}. Quedó en el historial.`,
      () => poner(r.id, { valor: antes }),
    );
  }

  function confirmar() {
    if (!abierta) return;
    const faltaReglamento = abierta.riesgo === "alto" && !reglamento;
    const faltaAutorizo = Boolean(abierta.autorizacion) && !autorizo;
    setErrorReglamento(faltaReglamento ? "Confirma que el reglamento la prevé" : undefined);
    setErrorAutorizo(faltaAutorizo ? "Confirma la autorización de los residentes" : undefined);
    if (faltaReglamento || faltaAutorizo) {
      document.getElementById(faltaReglamento ? "reglamento" : "autorizo")?.focus();
      return;
    }
    setTrabajando(true);
    setTimeout(() => {
      if (!intentar()) {
        setTrabajando(false);
        return setErrorDialogo(true);
      }
      poner(abierta.id, { activa: true });
      notificar(
        hoy.length
          ? `${abierta.nombre}: Activada. Les avisamos a ${unidadesTxt(hoy.length)} y ${abierta.efecto === "nota" ? "portería verá la nota" : "el bloqueo aplica"} desde el ${desde(dias)}. Quedó en el historial con tu confirmación.`
          : `${abierta.nombre}: Activada. Hoy no afecta a ninguna unidad. Quedó en el historial.`,
      );
      setTrabajando(false);
      setAbierta(null);
    }, 800);
  }

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/administradora/reglas" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar las reglas. Ninguna cambió.
      </Banner>
    );

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/administradora/reglas" />;

  if (estado === "cargando")
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        {[0, 1, 2].map((i) => (
          <Skeleton key={i} className="h-40 w-full rounded-lg" />
        ))}
      </div>
    );

  return (
    <>
      {errorDirecto && <ErrorAccion que="guardar el cambio">La regla sigue como estaba.</ErrorAccion>}
      {categorias.map((c) => (
        <Panel key={c} title={c}>
          <ul className="flex flex-col">
            {reglas
              .filter((r) => r.categoria === c)
              .map((r, i) => (
                <Fragment key={r.id}>
                  <li className={i > 0 ? "border-t-2 border-divider pt-4 mt-4" : undefined}>
                    {r.tipo === "interruptor" ? (
                      <div className="flex flex-col gap-2">
                        <Switch label={r.nombre} help={r.descripcion} checked={r.activa} onChange={(v) => cambiar(r, v)} />
                        {r.riesgo === "alto" && !r.activa && (
                          <p className="inline-flex items-center gap-1 self-start rounded-sm bg-tertiary-tint px-2 py-1 type-status text-on-tertiary-tint">
                            <Warning size={16} weight="bold" aria-hidden className="shrink-0" />
                            Con riesgo legal. Viene apagada.
                          </p>
                        )}
                        {r.activa && r.afectaMora && (
                          <p className="type-body-sm font-semibold text-text">
                            {hoy.length ? `Hoy afecta a ${unidadesTxt(hoy.length)}: ${hoy.join(", ")}` : "Hoy no afecta a ninguna unidad"}
                          </p>
                        )}
                      </div>
                    ) : (
                      <Select
                        label={r.nombre}
                        help={r.id === "cuotas-para-bloquear" ? `${r.descripcion} Avisamos al residente ${dias} días antes.` : r.descripcion}
                        value={r.valor}
                        className="max-w-reading"
                        controlClassName="tablet:max-w-filter"
                        onChange={(e) => cambiarParametro(r, Number(e.target.value))}
                      >
                        {r.opciones.map((o) => (
                          <option key={o} value={o}>
                            {r.unidad(o)}
                          </option>
                        ))}
                      </Select>
                    )}
                  </li>
                </Fragment>
              ))}
          </ul>
          {c === "Reservas" && <p className="type-body-sm text-text-secondary">Los horarios y cupos de cada zona común se configuran en Zonas comunes.</p>}
        </Panel>
      ))}

      <Dialog
        open={abierta !== null}
        onOpenChange={(o) => !o && setAbierta(null)}
        title={`¿Activar «${abierta?.nombre ?? ""}»?`}
        description={abierta?.descripcion}
        footer={
          <>
            <Button loading={trabajando} onClick={confirmar}>
              Activar
            </Button>
            <Button variant="ghost" onClick={() => setAbierta(null)}>
              Cancelar
            </Button>
          </>
        }
      >
        {abierta?.advertencia && <Banner tone="warning">{abierta.advertencia}</Banner>}
        {abierta?.afectaMora && (
          <div className="flex flex-col gap-1">
            <p className="type-label">{hoy.length ? `Hoy afecta a ${unidadesTxt(hoy.length)}` : "Hoy no afecta a ninguna unidad"}</p>
            {hoy.length > 0 && <p className="type-body-sm text-text-secondary">{hoy.join(", ")}. Tienen {cuotas === 1 ? "1 cuota vencida" : `${cuotas} cuotas vencidas o más`}.</p>}
            {hoy.length > 0 && <p className="type-body-sm text-text-secondary">Les avisamos hoy y {abierta.efecto === "nota" ? "portería verá la nota" : "el bloqueo aplica"} desde el {desde(dias)}.</p>}
          </div>
        )}
        {abierta?.enCurso && <p className="type-body-sm">{abierta.enCurso}</p>}
        {abierta?.riesgo === "alto" && (
          <div className="flex flex-col">
            <Checkbox
              id="reglamento"
              label="El reglamento del conjunto prevé esta regla"
              checked={reglamento}
              onChange={(e) => {
                setReglamento(e.target.checked);
                setErrorReglamento(undefined);
              }}
              aria-invalid={Boolean(errorReglamento)}
              aria-describedby={errorReglamento ? "reglamento-error" : undefined}
            />
            <FieldNote id="reglamento-error" error={errorReglamento} />
          </div>
        )}
        {abierta?.autorizacion && (
          <div className="flex flex-col">
            <Checkbox
              id="autorizo"
              label={abierta.autorizacion}
              checked={autorizo}
              onChange={(e) => {
                setAutorizo(e.target.checked);
                setErrorAutorizo(undefined);
              }}
              aria-invalid={Boolean(errorAutorizo)}
              aria-describedby={errorAutorizo ? "autorizo-error" : undefined}
            />
            <FieldNote id="autorizo-error" error={errorAutorizo} />
          </div>
        )}
        <p className="type-body-sm text-text-secondary">El cambio queda en el historial con tu nombre y la hora.</p>
        {errorDialogo && <ErrorAccion que="activar la regla" />}
      </Dialog>

      <Dialog
        open={cambioCuotas !== null}
        onOpenChange={(o) => !o && setCambioCuotas(null)}
        title={`¿Aplicar desde ${cambioCuotas === 1 ? "1 cuota vencida" : `${cambioCuotas} cuotas vencidas`}?`}
        description={`Aplica a las reglas activas: ${moraActivas.map((r) => r.nombre).join(", ")}.`}
        footer={
          <>
            <Button
              loading={trabajando}
              onClick={() => {
                const n = cambioCuotas!;
                setTrabajando(true);
                setTimeout(() => {
                  if (!intentar()) {
                    setTrabajando(false);
                    return setErrorDialogo(true);
                  }
                  const nuevas = afectadas(n).filter((x) => !hoy.includes(x));
                  poner("cuotas-para-bloquear", { valor: n });
                  notificar(
                    `Ahora aplica desde ${n === 1 ? "1 cuota vencida" : `${n} cuotas vencidas`} y afecta a ${unidadesTxt(afectadas(n).length)}.${nuevas.length ? ` Les avisamos a las ${nuevas.length} nuevas y aplica desde el ${desde(dias)}.` : ""} Quedó en el historial.`,
                  );
                  setTrabajando(false);
                  setCambioCuotas(null);
                }, 800);
              }}
            >
              Cambiar
            </Button>
            <Button variant="ghost" onClick={() => setCambioCuotas(null)}>
              Cancelar
            </Button>
          </>
        }
      >
        {cambioCuotas !== null && (
          <div className="flex flex-col gap-1">
            <p className="type-label">
              Pasa de {unidadesTxt(hoy.length)} a {unidadesTxt(afectadas(cambioCuotas).length)}
            </p>
            {afectadas(cambioCuotas).filter((x) => !hoy.includes(x)).length > 0 && (
              <p className="type-body-sm text-text-secondary">
                Se suman {afectadas(cambioCuotas).filter((x) => !hoy.includes(x)).join(", ")}. Les avisamos hoy y aplica desde el {desde(dias)}.
              </p>
            )}
            {afectadas(cambioCuotas).length < hoy.length && <p className="type-body-sm text-text-secondary">A las que salen se les levantan los bloqueos de inmediato.</p>}
          </div>
        )}
        {errorDialogo && <ErrorAccion que="guardar el cambio" />}
      </Dialog>

      <UndoToast
        open={aviso !== null}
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
    </>
  );
}
