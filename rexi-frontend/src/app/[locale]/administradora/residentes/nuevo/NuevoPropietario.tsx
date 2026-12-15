"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { X } from "@phosphor-icons/react";
import { residentes, residentesDeUnidad, unidades } from "@/data";
import { USE_DEMO_DATA } from "@/lib/constants";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox } from "@/components/ui/Choice";
import { Combobox } from "@/components/ui/Combobox";
import { Field } from "@/components/ui/Field";
import { ResultadoIncierto } from "@/components/ui/Estados";
import { Panel } from "@/app/_wireframes/Shell";
import { NuevoPropietarioApi } from "./NuevoPropietarioApi";

export type Campo = "nombre" | "documento" | "celular" | "correo" | "unidades";
export type Errores = Partial<Record<Campo, string>>;

export interface DatosPropietario {
  nombre: string;
  documento: string;
  celular: string;
  correo: string | null;
  unidades: string[];
  vive: boolean;
}

/** Con la API: unidades, dueño de hoy, correo con cuenta y guardar. `guardar` devuelve el problema si lo hubo. */
export interface ModoApi {
  opciones: { value: string; label: string; hint?: string }[];
  etiqueta: (unidad: string) => string;
  dueno: (unidad: string) => string | undefined;
  buscar: (correo: string) => Promise<{ nombre: string; unidad: string } | undefined>;
  guardar: (datos: DatosPropietario) => Promise<"error" | "incierto" | Errores | undefined>;
}

const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Datos de muestra para ver «error al guardar» con el formulario lleno (inventados). */
const muestra = { nombre: "Rosa Elena Galván", documento: "CC 9900000300", correo: "rosa.elena@example.com", celular: "+57 300 000 0300" };

export function NuevoPropietario({ estado }: { estado: string }) {
  return USE_DEMO_DATA ? <FormularioPropietario estado={estado} /> : <NuevoPropietarioApi />;
}

export function FormularioPropietario({ estado, api }: { estado: string; api?: ModoApi }) {
  const router = useRouter();
  /** Con la API: qué pasó al guardar. */
  const [fallo, setFallo] = useState<"error" | "incierto" | null>(null);
  // E2: invitar no se repite a ciegas. Si el servidor no respondió a tiempo, se revisa el directorio antes.
  const incierto = estado === "tiempo-agotado" || fallo === "incierto";
  const conError = estado === "error" || fallo === "error";
  const v = estado === "error" || estado === "tiempo-agotado" ? muestra : undefined;
  const [sinCorreo, setSinCorreo] = useState(false);
  const [elegidas, setElegidas] = useState<string[]>(estado === "error" || estado === "tiempo-agotado" ? ["A-503"] : []);
  const [err, setErr] = useState<Errores>({});
  const [enviando, setEnviando] = useState(false);
  const [existente, setExistente] = useState<{ nombre: string; unidad: string } | undefined>();

  const dueno = (u: string) => (api ? api.dueno(u) : residentesDeUnidad(u).find((r) => r.rol === "propietario")?.nombre);
  const etiqueta = (u: string) => (api ? api.etiqueta(u) : u);
  const opciones = api
    ? api.opciones.filter((o) => !elegidas.includes(o.value))
    : unidades
        .filter((u) => !elegidas.includes(u.id))
        .map((u) => {
          const p = residentesDeUnidad(u.id).find((r) => r.rol === "propietario");
          return { value: u.id, label: u.id, hint: p ? `Hoy: ${p.nombre}` : undefined };
        });

  function buscar(correo: string) {
    const c = correo.trim().toLowerCase();
    if (!api) {
      const r = residentes.find((x) => x.correo === c);
      return setExistente(r ? { nombre: r.nombre, unidad: r.unidadId } : undefined);
    }
    if (!CORREO.test(c)) return setExistente(undefined);
    void api.buscar(c).then(setExistente, () => setExistente(undefined));
  }

  async function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const next: Errores = {
      nombre: t("nombre") ? undefined : "Escribe el nombre completo",
      documento: t("documento") ? undefined : "Escribe el documento",
      celular: t("celular") ? undefined : "Escribe el celular",
      correo: sinCorreo
        ? undefined
        : !t("correo")
          ? "Escribe el correo o marca que no tiene"
          : !CORREO.test(t("correo"))
            ? "Revisa el correo. Le falta algo, como nombre@correo.com"
            : undefined,
      unidades: elegidas.length ? undefined : "Elige al menos una unidad",
    };
    const enfocar = (errores: Errores) => {
      setErr(errores);
      const primero = (Object.keys(errores) as Campo[]).find((k) => errores[k]);
      if (!primero) return false;
      const el = primero === "unidades" ? document.getElementById("unidades-campo")?.querySelector("input") : (form.elements.namedItem(primero) as HTMLElement | null);
      el?.focus();
      return true;
    };
    if (enfocar(next)) return;
    setEnviando(true);
    if (api) {
      setFallo(null);
      const r = await api.guardar({ nombre: t("nombre"), documento: t("documento"), celular: t("celular"), correo: sinCorreo ? null : t("correo"), unidades: elegidas, vive: d.get("vive") === "on" });
      setEnviando(false);
      if (r === "error" || r === "incierto") setFallo(r);
      else if (r) enfocar(r);
      return;
    }
    const usado = residentes.find((r) => r.correo === t("correo").toLowerCase());
    if (usado) return router.push(`/administradora/residentes/ficha?id=${usado.id}&agregada=${elegidas.join(",")}`);
    router.push(sinCorreo ? "/administradora/residentes/ficha?id=res-p-A-503&creado=1" : "/administradora/residentes?enviada=1");
  }

  return (
    <form noValidate onSubmit={(e) => void onSubmit(e)} className="flex flex-col gap-6">
      {incierto && <ResultadoIncierto revisar="el directorio de residentes" href="/administradora/residentes" etiqueta="Ver residentes" />}
      {conError && <Banner tone="error">No pudimos guardar al propietario. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.</Banner>}
      <Panel title="Datos">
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
            defaultValue={v?.correo}
            disabled={sinCorreo}
            help="Le llega la invitación para activar su cuenta."
            error={err.correo}
            required={!sinCorreo}
            onBlur={(e) => buscar(e.target.value)}
          />
          {existente && !sinCorreo && (
            <Banner tone="info">
              Ya tiene cuenta. Es {existente.nombre}, de {existente.unidad}. Las unidades que elijas se agregan a esa misma cuenta.
            </Banner>
          )}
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

      <Panel title="Unidades">
        <div id="unidades-campo" className="flex flex-col gap-2 tablet:max-w-reading">
          <Combobox
            label={elegidas.length ? "Agregar otra unidad" : "Unidad"}
            options={opciones}
            value={null}
            onChange={(u) => {
              setElegidas((x) => [...x, u]);
              setErr((x) => ({ ...x, unidades: undefined }));
            }}
            placeholder="Escribe la unidad, como A-101"
            help={elegidas.length ? undefined : "Si tiene varias, agrégalas todas. Tendrá una sola cuenta."}
            error={err.unidades}
            required={!elegidas.length}
          />
        </div>
        {elegidas.length > 0 && (
          <ul className="flex flex-col tablet:max-w-reading" aria-label="Unidades elegidas">
            {elegidas.map((u) => (
              <li key={u} className="flex min-h-target items-center justify-between gap-4 border-b-2 border-divider last:border-b-0">
                <span className="flex flex-col py-2">
                  <span className="type-body">{etiqueta(u)}</span>
                  {dueno(u) && <span className="type-body-sm text-text-secondary">Queda como copropietario junto a {dueno(u)}. Si la vendió, usa Cambiar propietario en su ficha.</span>}
                </span>
                <Button variant="ghost" iconOnly icon={X} label={`Quitar ${etiqueta(u)}`} onClick={() => setElegidas((x) => x.filter((y) => y !== u))} />
              </li>
            ))}
          </ul>
        )}
        <Checkbox name="vive" label="Vive en la unidad" defaultChecked help="Si no vive ahí, solo ve sus cuotas y sus arrendatarios, y no aparece en portería." />
      </Panel>

      {!incierto && (
      <ActionBar note={sinCorreo ? "Queda registrado sin cuenta." : "Le enviamos la invitación al guardar."}>
        <Button type="submit" loading={enviando}>
          {conError ? "Reintentar" : sinCorreo ? "Guardar sin cuenta" : existente ? "Agregar a su cuenta" : "Guardar e invitar"}
        </Button>
        <ButtonLink href="/administradora/residentes" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
      )}
    </form>
  );
}
