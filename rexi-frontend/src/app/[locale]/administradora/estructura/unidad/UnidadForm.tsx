"use client";

import { Combobox } from "@/components/ui/Combobox";
import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { torres, unidades, type Unidad } from "@/data";
import { formatPct } from "@/lib/format";
import { fieldErrors } from "@/lib/apiErrors";
import { useSaveUnit } from "@/modules/residential/hooks/useResidential";
import { UNBALANCED, type CreateUnitInput } from "@/modules/residential/types";
import { cuadra } from "../importacion";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Field } from "@/components/ui/Field";
import { Panel } from "@/app/_wireframes/Shell";

type Campo = "torreNueva" | "numero" | "piso" | "area" | "coeficiente" | "parqueaderos" | "ids" | "coefParqueadero" | "coefDeposito";
type Errores = Partial<Record<Campo, string>>;

const num = (n: number) => n.toLocaleString("es-CO", { maximumFractionDigits: 6 });

/**
 * Coeficiente en porcentaje. Con «%» se toma tal cual; sin «%», un número menor que 1 es ambiguo
 * (0,5 puede ser 0,5 % o 50 %), así que se pide escribir el «%».
 */
function leerCoeficiente(texto: string): { valor: number } | { error: string } | null {
  const limpio = texto.replace("%", "").replace(/\s/g, "").replace(",", ".");
  if (!limpio) return null;
  const n = Number(limpio);
  if (!Number.isFinite(n) || n <= 0 || n > 100) return { error: "Escribe el coeficiente como porcentaje, como 2,8125 %" };
  if (texto.includes("%") || n >= 1) return { valor: n };
  return { error: `¿Es ${num(n)} % o ${num(n * 100)} %? Escríbelo con el «%»` };
}


/** La unidad que se edita. Con la API, piso, área y coeficiente pueden venir vacíos. */
export type UnidadEditable = Omit<Unidad, "piso" | "areaM2" | "coeficiente"> & { piso: number | null; areaM2: number | null; coeficiente: number | null };

/** Con la API: conjunto, torres y método de cuota reales. Sin esto, el formulario usa los datos de ejemplo. */
export type ContextoApi = { complexId: string; unitId?: string; torres: { id: string; nombre: string }[]; fija: boolean };

/** Errores de la API (camelCase) → campos del formulario. */
const camposApi: Record<string, Campo> = {
  number: "numero",
  newTowerName: "torreNueva",
  floor: "piso",
  areaSqm: "area",
  coefficient: "coeficiente",
  parkingCoefficient: "coefParqueadero",
  storageCoefficient: "coefDeposito",
  assignedParking: "parqueaderos",
  parkingSlots: "ids",
};

const pct = (texto: string) => {
  if (!texto) return 0;
  const l = leerCoeficiente(texto.includes("%") ? texto : `${texto} %`);
  return l && "valor" in l ? l.valor : 0;
};

export function UnidadForm({ unidad, estado, api }: { unidad?: UnidadEditable; estado: string; api?: ContextoApi }) {
  const router = useRouter();
  const listaTorres = api?.torres ?? torres.map((t) => ({ id: t.id, nombre: t.nombre }));
  const guardar = useSaveUnit(api?.complexId ?? "", api?.unitId);
  const [errorApi, setErrorApi] = useState(false);
  const [torre, setTorre] = useState(unidad?.torreId ?? listaTorres[0]?.id ?? "nueva");
  const [err, setErr] = useState<Errores>({});
  const [enviando, setEnviando] = useState(false);
  // Escenario «Descuadre al guardar»: el coeficiente viene cambiado en 0,2 puntos (Supuesto del prototipo).
  const [coef, setCoef] = useState(unidad?.coeficiente != null ? `${num(estado === "descuadre" ? unidad.coeficiente + 0.2 : unidad.coeficiente)} %` : "");
  // Con cuota fija el coeficiente es opcional.
  const fija = api ? api.fija : estado === "cuota-fija";
  // Aviso de descuadre: aparece al primer intento de guardar; el segundo guarda igual (como en la importación).
  const [descuadre, setDescuadre] = useState<number | null>(null);
  const editando = Boolean(unidad);
  const lectura = leerCoeficiente(coef);
  const opcional = (texto: string) => {
    if (!texto) return undefined;
    const l = leerCoeficiente(texto.includes("%") ? texto : `${texto} %`);
    return l && "error" in l ? "Escríbelo como porcentaje, como 0,5 %" : undefined;
  };

  async function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const nombreTorre = torre === "nueva" ? t("torreNueva") : (listaTorres.find((x) => x.id === torre)?.nombre ?? "");
    const numero = t("numero");
    // Con la API la repetida la valida el servidor (422 en «number»).
    const repetida = !api && !editando && torre !== "nueva" && unidades.some((u) => u.torreId === torre && u.numero === numero);
    const parqueaderos = t("parqueaderos") ? Number(t("parqueaderos")) : 0;
    const ids = t("ids") ? t("ids").split(",").map((x) => x.trim()).filter(Boolean) : [];
    const next: Errores = {
      torreNueva: torre === "nueva" && !t("torreNueva") ? "Escribe el nombre de la torre" : undefined,
      numero: !numero ? "Escribe el número de la unidad" : repetida ? `La unidad ${numero} ya existe en la ${nombreTorre}` : undefined,
      piso: t("piso") && !/^\d+$/.test(t("piso")) ? "Escribe el piso en números" : undefined,
      area: t("area") && !(Number(t("area").replace(",", ".")) > 0) ? "Escribe el área en números, mayor que 0" : undefined,
      coeficiente: lectura === null ? (fija ? undefined : "Escribe el coeficiente, como 2,8125 %") : "error" in lectura ? lectura.error : undefined,
      coefParqueadero: opcional(t("coefParqueadero")),
      coefDeposito: opcional(t("coefDeposito")),
      parqueaderos: !Number.isInteger(parqueaderos) || parqueaderos < 0 ? "Escribe un número entero, 0 si no tiene" : undefined,
      ids: ids.length > parqueaderos ? `Escribiste ${ids.length} parqueaderos y asignaste ${parqueaderos}` : undefined,
    };
    setErr(next);
    const primero = (Object.keys(next) as Campo[]).find((k) => next[k]);
    if (primero) {
      (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
      return;
    }
    if (api) {
      const body: CreateUnitInput = {
        towerId: torre === "nueva" ? null : torre,
        newTowerName: torre === "nueva" ? t("torreNueva") : null,
        number: numero,
        floor: t("piso") ? Number(t("piso")) : null,
        areaSqm: t("area") ? Number(t("area").replace(",", ".")) : null,
        coefficient: lectura && "valor" in lectura ? lectura.valor : null,
        parkingCoefficient: pct(t("coefParqueadero")),
        storageCoefficient: pct(t("coefDeposito")),
        assignedParking: parqueaderos,
        parkingSlots: ids,
        storage: t("deposito") || null,
        // Segundo intento después del aviso: «Guardar de todos modos».
        confirmUnbalanced: descuadre !== null,
      };
      setEnviando(true);
      setErrorApi(false);
      try {
        await guardar.mutateAsync(body);
        router.push(`/administradora/estructura?guardada=${encodeURIComponent(unidad?.id ?? `${nombreTorre.replace(/^torre\s+/i, "")}-${numero}`)}`);
      } catch (error) {
        setEnviando(false);
        const p = error as { status?: number; code?: string; coefficientSum?: number };
        if (p.status === 409 && p.code === UNBALANCED && typeof p.coefficientSum === "number") return setDescuadre(p.coefficientSum);
        const campos = fieldErrors(error, camposApi);
        const primeroApi = (Object.keys(campos) as Campo[])[0];
        if (!primeroApi) return setErrorApi(true);
        setErr(campos);
        (form.elements.namedItem(primeroApi) as HTMLElement | null)?.focus();
      }
      return;
    }
    // Suma de coeficientes como quedaría con este cambio. Si no cuadra, se avisa antes de guardar.
    if (!fija && lectura && "valor" in lectura && descuadre === null) {
      const suma = unidades.reduce((s, u) => s + u.coeficiente + u.coeficienteParqueadero + u.coeficienteDeposito, 0) - (unidad?.coeficiente ?? 0) + lectura.valor;
      if (!cuadra(suma)) {
        setDescuadre(suma);
        return;
      }
    }
    setEnviando(true);
    const id = unidad?.id ?? `${nombreTorre.slice(-1).toUpperCase()}-${numero}`;
    router.push(`/administradora/estructura?guardada=${id}`);
  }

  return (
    <form noValidate onSubmit={(e) => void onSubmit(e)} className="flex flex-col gap-6">
      {(estado === "error" || errorApi) && <Banner tone="error">No pudimos guardar la unidad. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.</Banner>}

      <Panel title="Unidad">
        {/* Campos cortos: dos columnas de max-w-filter. */}
        <div className="grid gap-6 tablet:grid-cols-[repeat(2,minmax(0,var(--container-filter)))]">
          <Combobox
            label="Torre"
            name="torre"
            value={torre}
            onChange={setTorre}
            disabled={editando}
            help={editando ? "La torre y el número no cambian: son la llave para volver a importar" : undefined}
            options={[...listaTorres.map((t) => ({ value: t.id, label: t.nombre })), { value: "nueva", label: "Torre nueva" }]}
          />
          {torre === "nueva" && <Field label="Nombre de la torre" name="torreNueva" placeholder="Torre C" error={err.torreNueva} required />}
          <Field label="Número" name="numero" inputMode="numeric" defaultValue={unidad?.numero} readOnly={editando} error={err.numero} required />
          <Field label="Piso" name="piso" inputMode="numeric" defaultValue={unidad?.piso != null ? String(unidad.piso) : undefined} error={err.piso} />
          <Field label="Área en m²" name="area" inputMode="decimal" defaultValue={unidad?.areaM2 != null ? String(unidad.areaM2) : undefined} error={err.area} />
          <Field
            label="Coeficiente"
            name="coeficiente"
            inputMode="decimal"
            value={coef}
            onChange={(e) => {
              setCoef(e.target.value);
              setDescuadre(null);
              setErr((x) => ({ ...x, coeficiente: undefined }));
            }}
            help={lectura && "valor" in lectura ? `Se guardará como ${num(lectura.valor)} %` : fija ? "Opcional con cuota fija" : "En porcentaje, como 2,8125 %"}
            error={err.coeficiente}
            required={!fija}
          />
        </div>
      </Panel>

      <Panel title="Parqueaderos y depósito">
        <Field label="Parqueaderos asignados" name="parqueaderos" inputMode="numeric" defaultValue={String(unidad?.parqueaderosAsignados ?? 0)} help="0 si no tiene" error={err.parqueaderos} className="tablet:max-w-filter" />
        {/* Cada fila agrupa lo que se asigna con su coeficiente: parqueaderos en una, depósito en otra. */}
        <div className="grid max-w-reading gap-6 tablet:grid-cols-[minmax(0,1fr)_var(--container-filter)]">
          <Field label="Identificación de los parqueaderos" name="ids" defaultValue={unidad?.parqueaderos.join(", ")} help="Separados por coma: P-12, P-13" error={err.ids} />
          <Field label="Coeficiente del parqueadero" name="coefParqueadero" inputMode="decimal" defaultValue={unidad?.coeficienteParqueadero ? `${num(unidad.coeficienteParqueadero)} %` : undefined} help="Solo si tiene coeficiente propio" error={err.coefParqueadero} />
          <Field label="Depósito" name="deposito" defaultValue={unidad?.deposito} />
          <Field label="Coeficiente del depósito" name="coefDeposito" inputMode="decimal" defaultValue={unidad?.coeficienteDeposito ? `${num(unidad.coeficienteDeposito)} %` : undefined} help="Solo si tiene coeficiente propio" error={err.coefDeposito} />
        </div>
      </Panel>

      {descuadre !== null && (
        <Banner tone="warning">Con este cambio los coeficientes sumarían {formatPct(descuadre)}. Puedes guardar, pero no generar cuotas hasta que sumen 100 %.</Banner>
      )}

      <ActionBar>
        <Button type="submit" loading={enviando}>
          {estado === "error" || errorApi ? "Reintentar" : descuadre !== null ? "Guardar de todos modos" : "Guardar unidad"}
        </Button>
        <ButtonLink href="/administradora/estructura" variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
