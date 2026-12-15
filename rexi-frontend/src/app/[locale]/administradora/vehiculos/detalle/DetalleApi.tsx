"use client";

import { useState, type FormEvent } from "react";
import { Link } from "@/i18n/navigation";
import { CheckCircle, IdentificationCard } from "@phosphor-icons/react";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { urlDe } from "@/lib/archivos";
import { ErrorAccion } from "@/components/ui/Estados";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Radio } from "@/components/ui/Choice";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { FieldNote, TextArea } from "@/components/ui/Field";
import { UndoToast } from "@/components/ui/UndoToast";
import { Skeleton } from "@/components/ui/DataTable";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { unitLabel } from "@/modules/residential/types";
import { useComplexVehicle, useDecideVehicle, useVehicleCard } from "@/modules/security/hooks/useVehicles";
import type { AdminVehicleDetail } from "@/modules/security/types";
import { aEstado, aTipo } from "@/app/[locale]/residente/vehiculos/MisVehiculosApi";
import { deAlertaApi, motivosRechazo, textoAlerta, textoEstado, textoTipo } from "../datos";
import { OTRO } from "./Detalle";

type Falla = "aprobar" | "rechazar" | "dar de baja";

/** A4 Detalle del vehículo contra la API (CU-1.03.07 y .09). */
export function DetalleApi({ id }: { id: string }) {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const activo = listo ? complexId : null;
  const q = useComplexVehicle(activo, id);
  const decidir = useDecideVehicle(activo, id);
  const [rechazando, setRechazando] = useState(false);
  const [motivo, setMotivo] = useState<string | null>(null);
  const [errMotivo, setErrMotivo] = useState<string>();
  const [dandoBaja, setDandoBaja] = useState(false);
  const [aviso, setAviso] = useState<string | null>(null);
  const [deshacer, setDeshacer] = useState<string | null>(null);
  /** E1: la acción falló. El diálogo sigue abierto y lo elegido se conserva. */
  const [falla, setFalla] = useState<Falla | null>(null);

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No se pudo cargar el vehículo. Revisa la conexión e intenta de nuevo.
      </Banner>
    );

  if (!q.data)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-8 w-1/3" />
        <div className="grid gap-6 desktop:grid-cols-2">
          <Skeleton className="h-64 w-full rounded-lg" />
          <Skeleton className="h-64 w-full rounded-lg" />
        </div>
      </div>
    );

  const d = q.data;
  const v = d.vehicle;
  const unidad = unitLabel(v);
  const nombre = v.residentName?.split(" ")[0] ?? "el residente";

  async function cambiar(decision: "approve" | "reject" | "deactivate", que: Falla, reason?: string) {
    setFalla(null);
    try {
      await decidir.mutateAsync({ decision, reason });
      setRechazando(false);
      setDandoBaja(false);
      if (decision === "approve") setDeshacer(`${v.plate} aprobado. Portería ya lo ve como autorizado y le avisamos al residente.`);
      else if (decision === "reject") setDeshacer(`${v.plate} rechazado. Le avisamos a ${nombre} con el motivo.`);
      else setAviso(`${v.plate} dado de baja. Portería ya no lo ve como autorizado.`);
    } catch {
      setFalla(que);
    }
  }

  function rechazar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const otro = String(new FormData(e.currentTarget).get("otro") ?? "").trim();
    const texto = motivo === OTRO ? otro : motivo;
    const error = !motivo ? "Elige el motivo" : !texto ? "Escribe el motivo" : undefined;
    setErrMotivo(error);
    if (error) return (e.currentTarget.querySelector(motivo ? "textarea" : "input") as HTMLElement | null)?.focus();
    void cambiar("reject", "rechazar", texto!);
  }

  const estado = aEstado[v.status];
  const pendiente = v.status === "pendingApproval";

  return (
    <>
      <PageTitle title={v.plate} description={`${textoTipo[aTipo[v.type]]} ${v.brand}, ${v.color.toLowerCase()} | Unidad ${unidad}`} />
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}

      {pendiente && v.alerts.length > 0 && (
        <Banner tone="warning">
          <span className="flex flex-col gap-1">
            {v.alerts.map((a) => (
              <span key={a}>
                {textoAlerta[deAlertaApi[a]]}
                {a === "plateInOtherUnit" && d.otherUnit && (
                  <>
                    {" "}(
                    <Link href={`/administradora/vehiculos/detalle?id=${d.otherUnit.vehicleId}`} className="underline underline-offset-4">
                      {unitLabel(d.otherUnit)}
                    </Link>
                    )
                  </>
                )}
                .
              </span>
            ))}
            <span>Las alertas informan; tú decides si apruebas.</span>
          </span>
        </Banner>
      )}

      <div className="grid gap-6 desktop:grid-cols-2 desktop:items-start">
        <Panel title="Tarjeta de propiedad">
          {v.status === "rejected" ? (
            <p className="type-body text-text-secondary">Se guarda hasta que el residente la corrija.</p>
          ) : d.hasCard ? (
            <Tarjeta complexId={activo} detalle={d} />
          ) : (
            <p className="type-body text-text-secondary">Se borró al dar de baja el vehículo.</p>
          )}
          <dl>
            <Datum label="Placa registrada, para comparar">{v.plate}</Datum>
          </dl>
          <p className="type-body-sm text-text-secondary">Solo tú la ves. Portería nunca la ve.</p>
        </Panel>

        <Panel title="Registro">
          <dl className="grid gap-6 tablet:grid-cols-2">
            <Datum label="Estado">{textoEstado[estado]}</Datum>
            <Datum label="Registrado">{fechaConAnio(v.registeredAt.slice(0, 10))}</Datum>
            <Datum label="Residente">{v.residentName}</Datum>
            <Datum label="Unidad">{unidad}</Datum>
            <Datum label="Parqueaderos de la unidad">{d.parkingSlots.length ? d.parkingSlots.join(", ") : "Ninguno asignado"}</Datum>
            <Datum label="Registrado por">{v.origin === "import" ? "Importación" : "Residente"}</Datum>
            {v.status === "rejected" && <Datum label="Motivo del rechazo">{v.rejectionReason}</Datum>}
            {pendiente && d.correctedAt && (
              <Datum label="Reenviado tras corregir">{`${fechaCorta(d.correctedAt.slice(0, 10))}. Lo rechazaste por: ${d.correctedReason}`}</Datum>
            )}
            {v.status === "deactivated" && d.deactivatedAt && (
              <Datum label="Dado de baja">
                {d.deactivatedBy === "contractEnd"
                  ? `${fechaCorta(d.deactivatedAt.slice(0, 10))}. Solo, al cerrarse el acceso del arrendatario por fin de contrato`
                  : d.deactivatedBy === "resident"
                    ? `${fechaCorta(d.deactivatedAt.slice(0, 10))}. Por el residente` /* Supuesto: el prototipo no tiene este texto. */
                    : `${fechaCorta(d.deactivatedAt.slice(0, 10))}. Por la administración`}
              </Datum>
            )}
          </dl>
        </Panel>
      </div>

      {falla === "aprobar" && <ErrorAccion que="aprobar el vehículo" />}
      {pendiente && (
        <ActionBar>
          <Button loading={decidir.isPending && !rechazando} onClick={() => void cambiar("approve", "aprobar")}>
            Aprobar
          </Button>
          <Button variant="danger-outline" onClick={() => setRechazando(true)}>
            Rechazar
          </Button>
        </ActionBar>
      )}
      {v.status === "approved" && !deshacer && (
        <ActionBar>
          <Button variant="danger-outline" onClick={() => setDandoBaja(true)}>
            Dar de baja
          </Button>
        </ActionBar>
      )}
      <UndoToast
        open={deshacer !== null}
        message={deshacer ?? ""}
        onClose={() => setDeshacer(null)}
        onUndo={() => {
          decidir.mutate({ decision: "undo" });
          setDeshacer(null);
          setAviso(null);
        }}
      />

      <Dialog
        open={rechazando}
        onOpenChange={(o) => {
          setRechazando(o);
          setErrMotivo(undefined);
          setFalla(null);
        }}
        title={`Rechazar ${v.plate}`}
        description="El residente ve el motivo y puede corregirlo."
        footer={
          <>
            <Button type="submit" form="form-rechazo" variant="danger" loading={decidir.isPending}>
              Rechazar
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        <form id="form-rechazo" noValidate onSubmit={rechazar} className="flex flex-col gap-2">
          {falla === "rechazar" && <ErrorAccion que="rechazar el vehículo" />}
          <fieldset className="flex flex-col" aria-describedby={errMotivo && !motivo ? "motivo-note" : undefined}>
            <legend className="mb-2 type-label">Motivo</legend>
            {[...motivosRechazo, OTRO].map((m) => (
              <Radio key={m} name="motivo" value={m} label={m === OTRO ? "Otro" : m} checked={motivo === m} onChange={() => { setMotivo(m); setErrMotivo(undefined); }} />
            ))}
          </fieldset>
          {motivo === OTRO && <TextArea label="Escribe el motivo" name="otro" maxLength={160} error={errMotivo} />}
          {errMotivo && motivo !== OTRO && <FieldNote id="motivo-note" error={errMotivo} />}
        </form>
      </Dialog>

      <Dialog
        open={dandoBaja}
        onOpenChange={(o) => {
          setDandoBaja(o);
          setFalla(null);
        }}
        title={`¿Dar de baja ${v.plate}?`}
        description="Deja de salir como autorizado en portería desde ya. Le avisamos al residente."
        footer={
          <>
            <Button variant="danger" loading={decidir.isPending} onClick={() => void cambiar("deactivate", "dar de baja")}>
              Dar de baja
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        {falla === "dar de baja" ? <ErrorAccion que="dar de baja el vehículo" /> : null}
      </Dialog>
    </>
  );
}

/** La foto o el PDF de la tarjeta; mientras llega, el espacio reservado del prototipo. */
function Tarjeta({ complexId, detalle }: { complexId: string | null; detalle: AdminVehicleDetail }) {
  const v = detalle.vehicle;
  const f = useVehicleCard(complexId, v.id);
  const url = f.data ? urlDe(f.data) : null;
  const nombre = `Foto de la tarjeta de propiedad de ${v.plate}`;
  if (url && f.data?.type.startsWith("image/")) {
    // Blob local de la tarjeta: next/image no aplica.
    // eslint-disable-next-line @next/next/no-img-element
    return <img src={url} alt={nombre} className="max-h-96 w-full rounded-md bg-surface-subtle object-contain" />;
  }
  if (url) return <iframe src={url} title={nombre} className="h-96 w-full rounded-md bg-surface-subtle" />;
  return (
    <div role="img" aria-label={nombre} aria-busy={f.isPending} className="flex aspect-video flex-col items-center justify-center gap-2 rounded-md bg-surface-subtle text-text-tertiary">
      <IdentificationCard size={40} aria-hidden />
      <span className="type-caption">Foto de la tarjeta</span>
    </div>
  );
}
