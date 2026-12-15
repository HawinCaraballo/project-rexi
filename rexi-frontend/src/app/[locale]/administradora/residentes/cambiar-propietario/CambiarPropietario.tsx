"use client";

import { useRef, useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { AHORA, residentes, residentesDeUnidad, resumenCuenta } from "@/data";
import { formatCOP } from "@/lib/format";
import { fechaConAnio } from "@/lib/fechas";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Checkbox } from "@/components/ui/Choice";
import { Skeleton } from "@/components/ui/DataTable";
import { ResultadoIncierto } from "@/components/ui/Estados";
import { Field } from "@/components/ui/Field";
import { Datum, Panel } from "@/app/_wireframes/Shell";
import { loQueSeCierra, primerNombre } from "../datos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { CambiarPropietarioApi } from "./CambiarPropietarioApi";

export type Campo = "fecha" | "nombre" | "documento" | "correo" | "celular";
export type Errores = Partial<Record<Campo, string>>;
export type Nuevo = Record<Campo, string>;

/** Lo que el formulario muestra de la unidad. */
export interface DatosCambio {
  vendedor: { nombre: string; documento?: string; correo?: string };
  fichaHref: string;
  arrendatario?: string;
  otras: string[];
  saldo: number;
}

/** Con la API. `cambiar` devuelve los errores por campo, "error", "incierto" (sin respuesta) o nada si salió bien. */
export interface ApiCambio {
  comprador: (correo: string) => Promise<string | undefined>;
  cambiar: (n: Nuevo, sinCorreo: boolean) => Promise<Errores | "error" | "incierto" | undefined>;
  hoy: string;
}

const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const HOY = AHORA.slice(0, 10);

/** Datos de muestra del comprador (inventados), para ver los estados con el formulario lleno. */
const muestra = { fecha: "2026-12-05", nombre: "Hernando José Salgado", documento: "CC 9900000500", correo: "hernando.salgado@example.com", celular: "+57 300 000 0500" };

export function CambiarPropietario({ unidad, estado }: { unidad: string; estado: string }) {
  if (!USE_DEMO_DATA) return <CambiarPropietarioApi unidadId={unidad} />;
  const de = residentesDeUnidad(unidad);
  const vendedor = de.find((r) => r.rol === "propietario")!;
  const datos: DatosCambio = {
    vendedor,
    fichaHref: `/administradora/residentes/ficha?id=${vendedor.id}`,
    arrendatario: de.find((r) => r.rol === "arrendatario")?.nombre,
    otras: residentes.filter((r) => r.rol === "propietario" && r.nombre === vendedor.nombre && r.unidadId !== unidad).map((r) => r.unidadId),
    saldo: resumenCuenta(unidad).saldoPendiente,
  };
  return <FormularioCambio unidad={unidad} estado={estado} datos={datos} />;
}

export function FormularioCambio({ unidad, estado, datos, api }: { unidad: string; estado: string; datos: DatosCambio; api?: ApiCambio }) {
  const router = useRouter();
  const form = useRef<HTMLFormElement>(null);
  const [err, setErr] = useState<Errores>({});
  const [nuevo, setNuevo] = useState<Nuevo | null>(null);
  const [enviando, setEnviando] = useState(false);
  const [comprador, setComprador] = useState<string | undefined>();
  const [fallo, setFallo] = useState<"error" | "incierto" | null>(estado === "error" ? "error" : estado === "tiempo-agotado" ? "incierto" : null);
  // F6: el comprador puede no tener correo. Queda sin cuenta y portería lo encuentra por su documento.
  const [sinCorreo, setSinCorreo] = useState(estado === "sin-correo");
  const incierto = fallo === "incierto";
  const v = estado === "error" || estado === "tiempo-agotado" || estado === "sin-correo" ? muestra : undefined;
  const { vendedor, arrendatario, otras, saldo } = datos;
  const hoy = api?.hoy ?? HOY;

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const t = (k: Campo) => String(d.get(k) ?? "").trim();
    const usado = api ? undefined : residentes.find((r) => r.correo === t("correo").toLowerCase());
    const next: Errores = {
      fecha: !t("fecha") ? "Elige la fecha de la venta" : t("fecha") > hoy ? "La venta no puede ser en el futuro" : undefined,
      nombre: t("nombre") ? undefined : "Escribe el nombre completo",
      documento: !t("documento") ? "Escribe el documento" : vendedor.documento && t("documento") === vendedor.documento ? "Es el documento del propietario actual" : undefined,
      celular: t("celular") ? undefined : "Escribe el celular",
      correo: sinCorreo ? undefined : !t("correo") ? "Escribe el correo o marca que no tiene" : !CORREO.test(t("correo")) ? "Revisa el correo. Le falta algo, como nombre@correo.com" : vendedor.correo && t("correo").toLowerCase() === vendedor.correo ? "Es el correo del propietario actual" : undefined,
    };
    setErr(next);
    const primero = (Object.keys(next) as Campo[]).find((k) => next[k]);
    if (primero) {
      (e.currentTarget.elements.namedItem(primero) as HTMLElement | null)?.focus();
      return;
    }
    const n = { fecha: t("fecha"), nombre: t("nombre"), documento: t("documento"), correo: t("correo"), celular: t("celular") };
    if (!api || sinCorreo) {
      setComprador(sinCorreo ? undefined : usado?.nombre);
      return setNuevo(n);
    }
    void api.comprador(n.correo).then(
      (nombre) => {
        setComprador(nombre);
        setNuevo(n);
      },
      () => setFallo("error"),
    );
  }

  function confirmar() {
    setEnviando(true);
    const destino = `/administradora/residentes?cambio=${unidad}${sinCorreo ? "&sin-correo=1" : ""}`;
    if (!api) return void setTimeout(() => router.push(destino), 800);
    setFallo(null);
    void api.cambiar(nuevo!, sinCorreo).then((r) => {
      if (!r) return router.push(destino);
      setEnviando(false);
      setNuevo(null);
      if (r === "error" || r === "incierto") return setFallo(r);
      setErr(r);
      const campo = (Object.keys(r) as Campo[]).find((k) => r[k]);
      if (campo) (form.current?.elements.namedItem(campo) as HTMLElement | null)?.focus();
    });
  }

  const vend = primerNombre(vendedor.nombre);

  if (estado === "cargando")
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-24 w-full rounded-lg" />
        <Skeleton className="h-24 w-full rounded-lg" />
        <Skeleton className="h-64 w-full rounded-lg" />
      </div>
    );

  return (
    <form ref={form} noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {incierto && <ResultadoIncierto revisar="la ficha de la unidad" href={datos.fichaHref} etiqueta="Ver la ficha" />}
      {fallo === "error" && <Banner tone="error">No pudimos cambiar el propietario. Nada cambió todavía; revisa la conexión y vuelve a intentarlo.</Banner>}

      <Panel title="Propietario actual">
        <dl className="grid gap-6 tablet:grid-cols-3">
          <Datum label="Nombre">{vendedor.nombre}</Datum>
          <Datum label="Arrendatario">{arrendatario ?? "No tiene"}</Datum>
          <Datum label="Paz y salvo" numeric={saldo > 0}>{saldo > 0 ? `No, debe ${formatCOP(saldo)}` : "Sí, al día"}</Datum>
        </dl>
      </Panel>

      <Panel title="Venta">
        <Field label="Fecha de la venta" name="fecha" type="date" max={hoy} defaultValue={v?.fecha} error={err.fecha} required className="tablet:max-w-filter" />
      </Panel>

      <Panel title="Nuevo propietario">
        {/* C11: campos en el ancho de lectura; documento y celular en pareja. */}
        <Field label="Nombre completo" name="nombre" defaultValue={v?.nombre} autoComplete="off" error={err.nombre} required className="tablet:max-w-reading" />
        <div className="grid gap-6 tablet:max-w-reading tablet:grid-cols-2 tablet:items-start">
          <Field label="Documento" name="documento" defaultValue={v?.documento} help="Con el tipo, como CC 1234567890" error={err.documento} required />
          <Field label="Celular" name="celular" type="tel" inputMode="tel" defaultValue={v?.celular} error={err.celular} required />
        </div>
        <div className="flex flex-col gap-2 tablet:max-w-reading">
          <Field
            label="Correo"
            name="correo"
            type="email"
            inputMode="email"
            defaultValue={sinCorreo ? undefined : v?.correo}
            disabled={sinCorreo}
            help="Le llega la invitación para activar su cuenta."
            error={err.correo}
            required={!sinCorreo}
          />
          <Checkbox
            label="No tiene correo"
            checked={sinCorreo}
            onChange={(e) => {
              setSinCorreo(e.target.checked);
              setErr((x) => ({ ...x, correo: undefined }));
            }}
            help="Queda sin cuenta. Portería lo encuentra igual por su documento."
          />
        </div>
      </Panel>

      {!incierto && (
        <ActionBar>
          <Button type="submit">{fallo === "error" ? "Reintentar" : "Revisar el cambio"}</Button>
          <ButtonLink href={datos.fichaHref} variant="ghost">
            Cancelar
          </ButtonLink>
        </ActionBar>
      )}

      <Dialog
        open={nuevo !== null}
        onOpenChange={(o) => !o && setNuevo(null)}
        title={`¿Cambiar el propietario de ${unidad}?`}
        footer={
          <>
            <Button variant="danger" loading={enviando} onClick={confirmar}>
              Cambiar propietario
            </Button>
            <DialogClose asChild>
              <Button variant="ghost">Volver a revisar</Button>
            </DialogClose>
          </>
        }
      >
        {nuevo && (
          <ul className="flex list-disc flex-col gap-2 pl-6 type-body">
            <li>
              {vend} pierde el acceso a {unidad} desde el {fechaConAnio(nuevo.fecha)}. {loQueSeCierra}.
              {arrendatario && ` También se cierra el acceso de ${arrendatario}, su arrendatario.`}
            </li>
            {otras.length > 0 && <li>Conserva su acceso en {otras.join(", ")}.</li>}
            <li>{saldo > 0 ? `Sin paz y salvo. El saldo de ${formatCOP(saldo)} y el historial de pagos quedan en la unidad.` : "Con paz y salvo. El historial de pagos queda en la unidad."}</li>
            <li>
              {sinCorreo
                ? `${nuevo.nombre} queda sin cuenta. Portería lo encuentra por su documento.`
                : comprador
                  ? `${comprador} ya tiene cuenta. Le agregamos ${unidad} a la misma.`
                  : `Enviamos la invitación a ${nuevo.nombre} (${nuevo.correo}).`}
            </li>
          </ul>
        )}
      </Dialog>
    </form>
  );
}
