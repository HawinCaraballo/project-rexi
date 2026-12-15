"use client";

import { useState, type FormEvent } from "react";
import { CheckCircle, PaperPlaneTilt, PencilSimple, UserMinus } from "@phosphor-icons/react";
import { Estado } from "@/components/ui/Estado";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Field } from "@/components/ui/Field";
import { Skeleton } from "@/components/ui/DataTable";
import { ErrorAccion } from "@/components/ui/Estados";
import { Datum, PageTitle, Panel } from "@/app/_wireframes/Shell";
import { formatCOP } from "@/lib/format";
import { fechaConAnio, fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { useInvite, useResident, useRevoke } from "@/modules/residential/hooks/useResidents";
import type { ResidentDetail } from "@/modules/residential/residents";
import type { ApiError } from "@/types/api";
import { aEstado } from "@/app/[locale]/residente/vehiculos/MisVehiculosApi";
import { textoEstado as textoEstadoVehiculo } from "../../vehiculos/datos";
import { aCuenta, aRol } from "../DirectorioApi";
import { AVISO_CONTRATO, GRACIA_CONTRATO, loQueSeCierra, primerNombre, textoCuenta, textoRol } from "../datos";

const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Día de Bogotá (AAAA-MM-DD) de una fecha ISO. */
const dia = (iso: string) => new Date(iso).toLocaleDateString("en-CA", { timeZone: "America/Bogota" });

/** Días entre hoy (Bogotá) y un día AAAA-MM-DD; negativo si ya pasó. */
function diasHasta(d: string): number {
  const hoy = new Date().toLocaleDateString("en-CA", { timeZone: "America/Bogota" });
  return Math.round((Date.parse(`${d}T12:00:00Z`) - Date.parse(`${hoy}T12:00:00Z`)) / 86_400_000);
}

function sumarDias(d: string, n: number): string {
  const x = new Date(`${d}T12:00:00Z`);
  x.setUTCDate(x.getUTCDate() + n);
  return x.toISOString().slice(0, 10);
}

/** Contrato del arrendatario: por vencer (7 días antes) o en los 3 días de gracia (CU-1.06.09). */
function textoContrato(fin: string): string {
  const dias = diasHasta(fin);
  const cierre = fechaCorta(sumarDias(fin, GRACIA_CONTRATO));
  if (dias >= 0 && dias <= AVISO_CONTRATO) return `Contrato hasta el ${fechaConAnio(fin)}. Si el propietario no lo extiende, su acceso se cierra el ${cierre}.`;
  if (dias < 0) return `El contrato terminó el ${fechaCorta(fin)}. Si el propietario no lo extiende, su acceso se cierra el ${cierre}.`;
  return `Contrato hasta el ${fechaConAnio(fin)}.`;
}

/** Qué pasa con la cuenta, en una frase con hechos y fechas (los textos de la ficha del prototipo). */
function detalleCuenta(r: ResidentDetail, enviadaHoy: boolean): string {
  if (enviadaHoy) return "Invitación enviada hoy. El enlace vence en 7 días.";
  const f = fechaCorta(dia(r.accountAt));
  const vence = r.inviteExpiresAt ? fechaCorta(dia(r.inviteExpiresAt)) : "";
  switch (r.account) {
    case "invited":
      return `Invitación enviada el ${f}. El enlace vence el ${vence}.`;
    case "expired":
      return `Invitación enviada el ${f}. El enlace venció el ${vence} sin activarse.`;
    case "noAccount":
      return r.noAccountReason === "declinedConsent"
        ? `No aceptó la autorización de datos el ${f}. Portería lo encuentra por su documento.`
        : "No tiene correo registrado. Portería lo encuentra por su documento.";
    case "retired":
      return `Acceso cerrado el ${f}. ${loQueSeCierra}.`;
    default:
      return r.relation === "tenant" && r.contractEnd ? textoContrato(r.contractEnd) : "Su cuenta está activa.";
  }
}

/** A3 Ficha del residente contra la API (CU-1.06.03). */
export function FichaApi({ id, creado, agregada }: { id: string; creado: boolean; agregada?: string }) {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const activo = listo ? complexId : null;
  const q = useResident(activo, id);
  const invitar = useInvite(activo, id);
  const revocar = useRevoke(activo, id);
  const [revocando, setRevocando] = useState(false);
  const [aviso, setAviso] = useState<string | null>(creado ? "Propietario guardado sin cuenta." : agregada ? `${agregada.replaceAll(",", ", ")} agregada a su cuenta. Ya la ve en su selector de unidad.` : null);
  const [enviadaHoy, setEnviadaHoy] = useState(false);
  const [editando, setEditando] = useState(false);
  const [errCorreo, setErrCorreo] = useState<string>();
  /** E1: qué acción falló. El diálogo sigue abierto y lo escrito se conserva. */
  const [falla, setFalla] = useState<"reenviar" | "correo" | "revocar" | null>(null);

  if (q.isError) {
    const noExiste = (q.error as unknown as ApiError).status === 404;
    return noExiste ? (
      <Banner tone="error" action={<ButtonLink href="/administradora/residentes" size="sm" variant="secondary">Ver residentes</ButtonLink>}>
        Este residente ya no existe. Puede que el enlace sea viejo.
      </Banner>
    ) : (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No se pudo cargar la ficha. Revisa la conexión e intenta de nuevo.
      </Banner>
    );
  }
  const r = q.data;
  if (!r)
    return (
      <div aria-busy="true" className="flex flex-col gap-4">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-8 w-1/2" />
        <Skeleton className="h-6 w-1/3" />
        <Skeleton className="h-12 w-full" />
      </div>
    );

  const cuenta = aCuenta[r.account];
  const sinAutorizacion = r.account === "noAccount" && r.noAccountReason === "declinedConsent";
  const invitable = r.account === "invited" || r.account === "expired";
  const sinCuentaSinCorreo = r.account === "noAccount" && !sinAutorizacion;
  const retirable = r.relation === "tenant" && (r.account === "active" || r.account === "invited" || r.account === "expired");

  async function cerrarAcceso() {
    setFalla(null);
    try {
      await revocar.mutateAsync();
      setRevocando(false);
      setAviso(`Acceso de ${r!.name} cerrado. Le avisamos a ${r!.registeredBy ? primerNombre(r!.registeredBy) : "su propietario"}.`);
    } catch {
      setFalla("revocar");
    }
  }

  async function enviar(email?: string) {
    setFalla(null);
    try {
      const res = await invitar.mutateAsync(email);
      setEnviadaHoy(true);
      setEditando(false);
      setAviso(`Invitación enviada a ${res.email}. El enlace anterior ya no sirve.`);
    } catch (e) {
      const err = e as ApiError;
      if (email !== undefined && err.status === 409) return setErrCorreo(err.title);
      if (email !== undefined && err.status === 422) return setErrCorreo(err.errors?.email?.[0] ?? err.title);
      setFalla(email === undefined ? "reenviar" : "correo");
    }
  }

  function guardarCorreo(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const nuevo = String(new FormData(e.currentTarget).get("correo") ?? "").trim();
    const error = !nuevo ? "Escribe el correo" : !CORREO.test(nuevo) ? "Revisa el correo. Le falta algo, como nombre@correo.com" : undefined;
    setErrCorreo(error);
    if (error) {
      e.currentTarget.querySelector("input")?.focus();
      return;
    }
    void enviar(nuevo);
  }

  return (
    <>
      <PageTitle title={r.name} description={`${textoRol[aRol[r.relation]]} | Unidad ${r.unit}`} />
      {aviso && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {aviso}
        </p>
      )}

      <Panel title="Cuenta">
        <div className="flex flex-col gap-1">
          <p className="flex flex-wrap items-center gap-2 type-body font-semibold">
            <Estado>{textoCuenta[cuenta]}</Estado>
          </p>
          <p className="type-body text-text-secondary">{detalleCuenta(r, enviadaHoy)}</p>
        </div>
        {falla === "reenviar" && <ErrorAccion que="enviar la invitación" />}
        {(invitable || r.account === "noAccount" || retirable) && (
          <ButtonGroup align="end" stretch>
            {invitable && (
              <Button icon={PaperPlaneTilt} loading={invitar.isPending && !editando} onClick={() => void enviar()}>
                {r.account === "expired" ? "Enviar enlace nuevo" : "Reenviar invitación"}
              </Button>
            )}
            {/* Supuesto: si no aceptó la autorización, se le reenvía la invitación al mismo correo para que la acepte. */}
            {sinAutorizacion && (
              <Button icon={PaperPlaneTilt} loading={invitar.isPending && !editando} onClick={() => void enviar()}>
                Reenviar invitación
              </Button>
            )}
            {sinCuentaSinCorreo && (
              <Button icon={PaperPlaneTilt} onClick={() => setEditando(true)}>
                Invitar por correo
              </Button>
            )}
            {invitable && (
              <Button variant="ghost" icon={PencilSimple} onClick={() => setEditando(true)}>
                Corregir el correo
              </Button>
            )}
            {retirable && (
              <Button variant="danger-outline" icon={UserMinus} onClick={() => setRevocando(true)}>
                Revocar acceso
              </Button>
            )}
          </ButtonGroup>
        )}
      </Panel>

      <Panel title="Datos">
        <dl className="grid gap-6 tablet:grid-cols-2">
          <Datum label="Documento">{r.document}</Datum>
          <Datum label="Celular">{r.phone}</Datum>
          <Datum label="Correo">{r.email ? <span className="break-all">{r.email}</span> : "Sin correo"}</Datum>
          {r.relation === "owner" ? (
            <Datum label="Vive en la unidad">{r.livesInUnit ? "Sí" : "No, la arrienda"}</Datum>
          ) : (
            <Datum label="Lo registró">{r.registeredBy ? `${r.registeredBy}, propietario` : "La administración"}</Datum>
          )}
        </dl>
      </Panel>

      <Panel title={`Unidad ${r.unit}`}>
        {r.housemates.length > 0 ? (
          <ul className="flex flex-col">
            {r.housemates.map((h) => (
              <li key={h.id} className="flex min-h-target flex-wrap items-center justify-between gap-x-4 border-b-2 border-divider py-2 last:border-b-0">
                <span className="type-body">
                  {h.name} <span className="text-text-secondary">| {textoRol[aRol[h.relation]]}</span>
                </span>
                <ButtonLink href={`/administradora/residentes/ficha?id=${h.id}`} size="sm" variant="ghost">
                  Ver <span className="sr-only">a {h.name}</span>
                </ButtonLink>
              </li>
            ))}
          </ul>
        ) : (
          <p className="type-body text-text-secondary">Nadie más registrado en esta unidad.</p>
        )}
        {r.otherUnits.length > 0 && <p className="type-body-sm text-text-secondary">También es propietario de {r.otherUnits.join(", ")}.</p>}
        {r.relation === "owner" && r.account !== "retired" && (
          <div>
            <ButtonLink href={`/administradora/residentes/cambiar-propietario?unidad=${r.unitId}`} variant="secondary">
              Cambiar propietario
            </ButtonLink>
          </div>
        )}
      </Panel>

      <div className="grid gap-6 desktop:grid-cols-2 desktop:items-start">
        <Panel title="Vehículos">
          {r.vehicles.length ? (
            <ul className="flex flex-col">
              {r.vehicles.map((x) => (
                <li key={x.id} className="flex min-h-target flex-wrap items-center justify-between gap-x-4 border-b-2 border-divider py-2 last:border-b-0">
                  <span className="flex items-center gap-3 type-body">
                    {x.plate}
                    <Estado>{textoEstadoVehiculo[aEstado[x.status]]}</Estado>
                  </span>
                  <ButtonLink href={`/administradora/vehiculos/detalle?id=${x.id}`} size="sm" variant="ghost">
                    Ver <span className="sr-only">{x.plate}</span>
                  </ButtonLink>
                </li>
              ))}
            </ul>
          ) : (
            <p className="type-body text-text-secondary">Sin vehículos registrados.</p>
          )}
        </Panel>

        <Panel title="Núcleo familiar">
          {r.family.length ? (
            <ul className="flex flex-col">
              {r.family.map((f) => (
                <li key={f.document} className="flex min-h-target items-center border-b-2 border-divider py-2 type-body last:border-b-0">
                  {f.name} <span className="ml-2 text-text-secondary">| {f.document}</span>
                </li>
              ))}
            </ul>
          ) : (
            <p className="type-body text-text-secondary">Nadie registrado.</p>
          )}
        </Panel>

        <Panel title="Visitantes">
          {r.visitors.length ? (
            <ul className="flex flex-col">
              {r.visitors.map((x) => (
                <li key={x.id} className="flex min-h-target items-center border-b-2 border-divider py-2 type-body last:border-b-0">
                  {x.name} <span className="ml-2 text-text-secondary">| {x.kind === "frequent" ? "Frecuente" : fechaCorta(x.startsAt)}</span>
                </li>
              ))}
            </ul>
          ) : (
            <p className="type-body text-text-secondary">Sin visitantes registrados.</p>
          )}
        </Panel>

        <Panel title="Estado de cuenta">
          <dl>
            <Datum label="Saldo de la unidad" numeric={r.balanceDue > 0}>
              {r.balanceDue <= 0
                ? "Al día"
                : r.overdueCount > 0
                  ? `${formatCOP(r.balanceDue)} | ${r.overdueCount === 1 ? "1 cuota vencida" : `${r.overdueCount} cuotas vencidas`}`
                  : formatCOP(r.balanceDue)}
            </Datum>
          </dl>
          <div>
            <ButtonLink href={`/administradora/cuotas/estado-de-cuenta?unidad=${r.unitId}`} size="sm" variant="ghost">
              Ver estado de cuenta
            </ButtonLink>
          </div>
        </Panel>
      </div>

      <Dialog
        open={editando}
        onOpenChange={(o) => {
          setEditando(o);
          setErrCorreo(undefined);
          setFalla(null);
        }}
        title={sinCuentaSinCorreo ? "Invitar por correo" : "Corregir el correo"}
        description={sinCuentaSinCorreo ? "Le enviamos la invitación para activar su cuenta." : "Le enviamos un enlace nuevo. El anterior deja de servir."}
        footer={
          <>
            <Button type="submit" form="form-correo" loading={invitar.isPending}>
              {sinCuentaSinCorreo ? "Guardar e invitar" : "Guardar y reenviar"}
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        <form id="form-correo" noValidate onSubmit={guardarCorreo} className="flex flex-col gap-4">
          {falla === "correo" && <ErrorAccion que="enviar la invitación" />}
          <Field label="Correo" name="correo" type="email" inputMode="email" defaultValue={sinCuentaSinCorreo ? undefined : (r.email ?? undefined)} error={errCorreo} required />
        </form>
      </Dialog>

      <Dialog
        open={revocando}
        onOpenChange={(o) => {
          setRevocando(o);
          setFalla(null);
        }}
        title={`¿Revocar el acceso de ${r.name}?`}
        description={`Deja de entrar a la app de inmediato. ${loQueSeCierra}. Le avisamos al propietario.`}
        footer={
          <>
            <Button variant="danger" loading={revocar.isPending} onClick={() => void cerrarAcceso()}>
              Revocar acceso
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Cancelar</Button>
            </DialogClose>
          </>
        }
      >
        {falla === "revocar" ? <ErrorAccion que="revocar el acceso" /> : null}
      </Dialog>
    </>
  );
}
