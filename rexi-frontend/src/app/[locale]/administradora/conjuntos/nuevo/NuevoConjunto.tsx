"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import type { Conjunto } from "@/data";
import { USE_DEMO_DATA } from "@/lib/constants";
import { fieldErrors } from "@/lib/apiErrors";
import { useCreateComplex, useUpdateComplex } from "@/modules/residential/hooks/useResidential";
import type { ComplexInput } from "@/modules/residential/types";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Radio } from "@/components/ui/Choice";
import { Skeleton } from "@/components/ui/DataTable";
import { TiempoAgotado } from "@/components/ui/Estados";
import { Field, MoneyField, Select } from "@/components/ui/Field";
import { Panel } from "@/app/_wireframes/Shell";

type Campo = "nombre" | "nit" | "direccion" | "ciudad" | "valor";
type Errores = Partial<Record<Campo, string>>;

/** NIT colombiano con dígito de verificación: 900123456-7 o 900.123.456-7. */
const NIT = /^\d{3}\.?\d{3}\.?\d{3}-\d$/;

/** Datos de muestra para ver el estado «error al guardar» con el formulario lleno. */
/** Supuesto: presupuesto nuevo de ejemplo para el escenario «Presupuesto cambiado» (aprobado en una asamblea extraordinaria). */
const PRESUPUESTO_NUEVO = "320000000";

const muestra = { nombre: "Edificio Palma Real", nit: "900.000.003-2", ciudad: "Cereté", direccion: "Carrera 00 # 00-00", valor: "184000000" };

/** Lo que el formulario necesita del conjunto. `presupuestoAnual` es el valor de la cuota según el método: presupuesto o cuota fija. */
export type DatosConjunto = Pick<Conjunto, "id" | "nombre" | "nit" | "ciudad" | "direccion" | "metodoCuota" | "diaLimitePago"> & { presupuestoAnual: number | null };

/** Errores de la API (camelCase) → campos del formulario. */
const camposApi: Record<string, Campo> = { name: "nombre", nit: "nit", city: "ciudad", address: "direccion", annualBudget: "valor", fixedMonthlyFee: "valor" };

/** Crear conjunto o, con `actual`, editar sus datos (presupuesto incluido). */
export function NuevoConjunto({ estado, actual }: { estado: string; actual?: DatosConjunto }) {
  const router = useRouter();
  const crear = useCreateComplex();
  const actualizar = useUpdateComplex(actual?.id ?? "");
  const [errorApi, setErrorApi] = useState(false);
  const editando = Boolean(actual);
  const guardado = actual?.presupuestoAnual == null ? "" : String(actual.presupuestoAnual);
  const v = actual
    ? { nombre: actual.nombre, nit: actual.nit, ciudad: actual.ciudad, direccion: actual.direccion, valor: estado === "presupuesto-cambiado" ? PRESUPUESTO_NUEVO : guardado }
    : estado === "error"
      ? muestra
      : undefined;
  const [metodo, setMetodo] = useState<"coeficiente" | "fija">(actual?.metodoCuota ?? "coeficiente");
  const [err, setErr] = useState<Errores>({});
  const [enviando, setEnviando] = useState(false);
  const [valor, setValor] = useState(v?.valor ?? "");
  // Presupuesto cambiado a mitad de año: solo al editar, con cuota por coeficiente y un valor distinto al guardado.
  const cambiaPresupuesto = Boolean(actual) && actual?.metodoCuota === "coeficiente" && metodo === "coeficiente" && Boolean(valor) && Boolean(guardado) && valor !== guardado;

  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/administradora/conjuntos/datos" />;
  if (estado === "cargando")
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando los datos del conjunto</span>
        {[0, 1].map((i) => (
          <div key={i} className="flex flex-col gap-4 rounded-lg bg-surface shadow-card p-card">
            <Skeleton className="h-6 w-40" />
            <Skeleton className="h-12 w-full max-w-reading" />
            <Skeleton className="h-12 w-full max-w-reading" />
          </div>
        ))}
      </div>
    );

  async function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const valor = Number(t("valor").replace(/\D/g, ""));
    const next: Errores = {
      nombre: t("nombre") ? undefined : "Escribe el nombre del conjunto",
      nit: !t("nit") ? "Escribe el NIT" : NIT.test(t("nit")) ? undefined : "Escríbelo con el dígito de verificación, como 900123456-7",
      ciudad: t("ciudad") ? undefined : "Escribe la ciudad",
      direccion: t("direccion") ? undefined : "Escribe la dirección",
      valor: valor > 0 ? undefined : metodo === "coeficiente" ? "Escribe el presupuesto anual aprobado" : "Escribe el valor de la cuota mensual",
    };
    setErr(next);
    const primero = (Object.keys(next) as Campo[]).find((k) => next[k]);
    if (primero) {
      (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
      return;
    }
    setEnviando(true);
    if (USE_DEMO_DATA) {
      router.push(editando ? "/administradora/estructura?guardada=datos" : "/administradora/estructura?estado=vacio&nuevo=1");
      return;
    }
    const input: ComplexInput = {
      name: t("nombre"),
      nit: t("nit"),
      city: t("ciudad"),
      address: t("direccion"),
      feeMethod: metodo === "coeficiente" ? "coefficient" : "fixed",
      annualBudget: metodo === "coeficiente" ? valor : null,
      fixedMonthlyFee: metodo === "fija" ? valor : null,
      paymentDeadlineDay: Number(t("dia")) || 15,
    };
    setErrorApi(false);
    try {
      await (editando ? actualizar : crear).mutateAsync(input);
      router.push(editando ? "/administradora/estructura?guardada=datos" : "/administradora/estructura?nuevo=1");
    } catch (error) {
      setEnviando(false);
      const campos = fieldErrors(error, camposApi);
      const primeroApi = (Object.keys(campos) as Campo[])[0];
      if (!primeroApi) return setErrorApi(true);
      setErr(campos);
      (form.elements.namedItem(primeroApi) as HTMLElement | null)?.focus();
    }
  }

  return (
    <form noValidate onSubmit={(e) => void onSubmit(e)} className="flex flex-col gap-6">
      {(estado === "error" || errorApi) && <Banner tone="error">No pudimos {editando ? "guardar los cambios" : "crear el conjunto"}. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.</Banner>}

      <Panel title="Identificación">
        <div className="grid max-w-reading gap-6 tablet:grid-cols-2">
          <Field label="Nombre" name="nombre" defaultValue={v?.nombre} autoComplete="off" error={err.nombre} required className="tablet:col-span-2" />
          <Field label="NIT" name="nit" defaultValue={v?.nit} inputMode="text" autoComplete="off" help="Con el dígito de verificación" error={err.nit} required />
          <Field label="Ciudad" name="ciudad" defaultValue={v?.ciudad} autoComplete="address-level2" error={err.ciudad} required />
          <Field label="Dirección" name="direccion" defaultValue={v?.direccion} autoComplete="street-address" error={err.direccion} required className="tablet:col-span-2" />
        </div>
      </Panel>

      <Panel title="Cuota de administración">
        <fieldset className="flex flex-col gap-2">
          <legend className="mb-2 type-label">Cómo se calcula</legend>
          <Radio name="metodo" label="Por coeficiente" help="Cada unidad paga según su coeficiente de copropiedad." checked={metodo === "coeficiente"} onChange={() => setMetodo("coeficiente")} />
          <Radio name="metodo" label="Fija" help="Todas las unidades pagan lo mismo." checked={metodo === "fija"} onChange={() => setMetodo("fija")} />
        </fieldset>
        <div className="flex flex-col gap-6 tablet:flex-row">
          <MoneyField
            label={metodo === "coeficiente" ? "Presupuesto anual aprobado" : "Cuota mensual por unidad"}
            name="valor"
            defaultValue={v?.valor}
            onValueChange={setValor}
            help={metodo === "coeficiente" ? "El que aprobó la asamblea" : undefined}
            error={err.valor}
            required
            className="w-full tablet:max-w-filter"
          />
          <Select label="Día límite de pago" className="w-full tablet:max-w-filter" name="dia" defaultValue={String(actual?.diaLimitePago ?? 15)} help="Del 1 al 28, para que exista en todos los meses">
            {Array.from({ length: 28 }, (_, i) => i + 1).map((n) => (
              <option key={n} value={n}>
                {n} de cada mes
              </option>
            ))}
          </Select>
        </div>
      </Panel>

      {/* Supuesto: el presupuesto nuevo aplica desde la próxima cuota sin generar; las generadas no cambian. */}
      {cambiaPresupuesto && <Banner tone="warning" live>El presupuesto cambia a mitad de año. Aplica desde la próxima cuota que generes y las ya generadas no cambian.</Banner>}

      <ActionBar note={editando ? undefined : "Después cargas sus torres y unidades."}>
        <Button type="submit" loading={enviando}>
          {estado === "error" || errorApi ? "Reintentar" : editando ? "Guardar cambios" : "Crear conjunto"}
        </Button>
        <ButtonLink href={editando ? "/administradora/estructura" : "/administradora/conjuntos"} variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
