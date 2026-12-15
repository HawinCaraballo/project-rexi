"use client";

import { iconoDeVehiculo } from "@/components/ui/iconos";
import { ChoiceTile } from "@/components/ui/ChoiceTile";
import { useState, useSyncExternalStore, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox } from "@/components/ui/Choice";
import { Field } from "@/components/ui/Field";
import { FileField } from "@/components/ui/FileField";
import { AHORA, residentePrincipal } from "@/data";
import { actualizarDemo, idDemo, useDemo } from "@/lib/demo/store";
import { PageTitle, Panel } from "@/app/_wireframes/Shell";
import {
  limpiarPlaca,
  mientrasTanto,
  pidenFotoNueva,
  placaValida,
  vehiculoDelResidente,
  vehiculoPorId,
  vehiculosDeUnidad,
  type VehiculoAdmin,
} from "../../../administradora/vehiculos/datos";
import { hogarDe } from "../../hogar/hogar";
import { USE_DEMO_DATA } from "@/lib/constants";
import { RegistrarVehiculoApi } from "./RegistrarVehiculoApi";

type Campo = "placa" | "marca" | "color" | "tarjeta";
type Errores = Partial<Record<Campo, string>>;

const ejemplo = { carro: "ABC123", moto: "ABC12D" } as const;

/** Datos inventados para ver la falla al subir la foto con el formulario lleno. */
const muestra = { placa: "MNP382", marca: "Mazda", color: "Rojo" };
/** Placa diplomática inventada para ver «Mi placa tiene otro formato». */
const muestraOtroFormato = { placa: "CD0412", marca: "Toyota", color: "Blanco" };

const HOY = AHORA.slice(0, 10);
/** El residente de la demo (A-103) y su unidad. */
const demo = hogarDe("vive");

const sinSuscripcion = () => () => {};
/** `false` en el servidor y en la hidratación; `true` cuando ya se leyó el almacén del navegador. */
const useMontado = () => useSyncExternalStore(sinSuscripcion, () => true, () => false);

export function RegistrarVehiculo(props: { unidad: string; id?: string; estado: string }) {
  return USE_DEMO_DATA ? <RegistrarVehiculoDemo {...props} /> : <RegistrarVehiculoApi id={props.id} />;
}

/** Lo que el formulario manda al guardar con API. */
export interface VehiculoNuevo {
  tipo: "carro" | "moto";
  placa: string;
  marca: string;
  color: string;
  otroFormato: boolean;
  /** Al corregir o editar puede faltar: se usa la que ya estaba. */
  tarjeta: File | null;
}

/** Resultado del guardado con API: la placa repetida va al campo; otra falla conserva lo escrito. */
export type ResultadoGuardar = "ok" | "placa-repetida" | "fallo";

/** Busca en el almacén de la demo el vehículo a corregir o editar (`id`) y monta el formulario con sus datos. */
function RegistrarVehiculoDemo({ unidad, id, estado }: { unidad: string; id?: string; estado: string }) {
  const { vehiculos } = useDemo();
  const montado = useMontado();
  const actual = id ? vehiculoPorId(id, vehiculos) : undefined;
  const enUnidad = actual?.unidadId ?? unidad;
  return (
    <>
      <PageTitle title={actual ? `${actual.estado === "rechazado" ? "Corregir" : "Editar"} ${actual.placa}` : "Registrar vehículo"} description={`Unidad ${enUnidad}`} />
      {/* Se vuelve a montar al leer el almacén: el formulario arranca con los datos guardados, no con los de ejemplo. */}
      <Formulario key={String(montado)} unidad={enUnidad} actual={actual} estado={estado} vehiculos={vehiculos} />
    </>
  );
}

/**
 * Registrar un vehículo o, con `actual`, corregir uno rechazado (vuelve a revisión).
 * Con `guardar` (API) el formulario manda los datos y la API decide la placa repetida; sin él, guarda en el almacén de la demo.
 */
export function Formulario({
  unidad,
  actual,
  estado,
  vehiculos,
  guardar,
}: {
  unidad: string;
  actual?: VehiculoAdmin;
  estado: string;
  vehiculos: VehiculoAdmin[];
  guardar?: (v: VehiculoNuevo) => Promise<ResultadoGuardar>;
}) {
  const router = useRouter();
  const [tipo, setTipo] = useState<"carro" | "moto">(actual?.tipo ?? "carro");
  const [archivo, setArchivo] = useState<File | null>(null);
  // En «falla al subir la foto» el formulario ya viene lleno, como quedó antes del corte.
  const v = actual ?? (estado === "sin-conexion" ? muestra : estado === "otro-formato" ? muestraOtroFormato : undefined);
  // M17: placas diplomáticas, antiguas o extranjeras no cumplen el formato; sin esta salida el formulario queda en bucle.
  const [otroFormato, setOtroFormato] = useState(estado === "otro-formato");
  const [err, setErr] = useState<Errores>({});
  const [enviando, setEnviando] = useState(false);
  const [fallo, setFallo] = useState(estado === "sin-conexion");
  const fotoNueva = Boolean(actual?.motivoRechazo && pidenFotoNueva.includes(actual.motivoRechazo));
  const editandoAprobado = actual && actual.estado !== "rechazado";

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const placa = limpiarPlaca(t("placa"));
    const repetida = vehiculosDeUnidad(unidad, vehiculos).some((v) => v.placa === placa && v.id !== actual?.id && v.estado !== "dado_de_baja");
    const next: Errores = {
      placa: !placa
        ? "Escribe la placa"
        : !otroFormato && !placaValida(tipo, placa)
          ? `Escríbela como ${ejemplo[tipo]}: tres letras y ${tipo === "carro" ? "tres números" : "dos números y una letra"}`
          : repetida
            ? "Ya registraste esta placa"
            : undefined,
      marca: t("marca") ? undefined : "Escribe la marca",
      color: t("color") ? undefined : "Escribe el color",
      tarjeta: archivo || (actual && !fotoNueva) ? undefined : fotoNueva ? "Sube una foto nueva. La anterior fue rechazada" : "Sube la foto de la tarjeta de propiedad",
    };
    setErr(next);
    const primero = (Object.keys(next) as Campo[]).find((k) => next[k]);
    const form = e.currentTarget;
    if (primero) return (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
    setEnviando(true);
    setFallo(false);
    if (guardar) {
      void guardar({ tipo, placa, marca: t("marca"), color: t("color"), otroFormato, tarjeta: archivo }).then((r) => {
        if (r === "ok") return;
        setEnviando(false);
        if (r === "placa-repetida") {
          setErr({ placa: "Ya registraste esta placa" });
          (form.elements.namedItem("placa") as HTMLElement | null)?.focus();
        } else setFallo(true);
      });
      return;
    }
    const marca = t("marca");
    const color = t("color");
    const vehiculoId = actual?.id ?? idDemo("veh");
    setTimeout(() => {
      // Queda en el almacén de la demo: la administradora lo ve en su lista para aprobarlo.
      actualizarDemo((d) => {
        let nuevo: VehiculoAdmin;
        if (actual?.estado === "aprobado" && placa === actual.placa && !archivo) {
          // Solo cambió la marca, el color o el tipo: sigue aprobado.
          nuevo = { ...actual, tipo, marca, color };
        } else {
          const residente = actual ? undefined : unidad === demo.unidad ? demo.yo : residentePrincipal(unidad);
          nuevo = vehiculoDelResidente(
            { id: vehiculoId, unidadId: unidad, residenteId: actual?.residenteId ?? residente!.id, tipo, placa, marca, color },
            {
              registrado: actual?.registrado ?? HOY,
              titular: actual?.titular ?? residente!.nombre,
              otroFormato,
              corregido: actual?.estado === "rechazado" && actual.motivoRechazo ? { fecha: HOY, motivo: actual.motivoRechazo } : actual?.corregido,
            },
            d.vehiculos,
          );
        }
        return { ...d, vehiculos: actual ? d.vehiculos.map((x) => (x.id === nuevo.id ? nuevo : x)) : [nuevo, ...d.vehiculos] };
      });
      router.push(`/residente/vehiculos?unidad=${unidad}&enviado=${vehiculoId}`);
    }, 1000);
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {actual?.motivoRechazo && (
        <Banner tone="error">
          La administración lo rechazó. {actual.motivoRechazo}.
        </Banner>
      )}
      {editandoAprobado && (
        <Banner tone="info">
          Si cambias la placa o la tarjeta, vuelve a revisión. Mientras tanto la placa de hoy sigue autorizada.
        </Banner>
      )}
      {fallo && (
        <Banner tone="error">
          No pudimos subir la foto. Lo que escribiste sigue aquí; elige la foto otra vez y reintenta.
        </Banner>
      )}
      <Panel title="Vehículo">
        <fieldset className="flex flex-col gap-2">
          <legend className="mb-2 type-label">Tipo</legend>
          <div className="grid max-w-filter grid-cols-2 gap-2">
            <ChoiceTile name="tipo" value="carro" label="Carro" icon={iconoDeVehiculo("carro")} checked={tipo === "carro"} onChange={() => setTipo("carro")} />
            <ChoiceTile name="tipo" value="moto" label="Moto" icon={iconoDeVehiculo("moto")} checked={tipo === "moto"} onChange={() => setTipo("moto")} />
          </div>
        </fieldset>
        <Field
          label="Placa"
          name="placa"
          defaultValue={v?.placa}
          autoCapitalize="characters"
          autoComplete="off"
          help={otroFormato ? "Tal como aparece en la placa" : `Como ${ejemplo[tipo]}`}
          error={err.placa}
          required
          className="tablet:max-w-filter"
        />
        {/* Supuesto: la administración valida la placa con la tarjeta de propiedad, como en cualquier registro. */}
        <Checkbox
          label="Mi placa tiene otro formato"
          help="Diplomática, antigua o de otro país. La administración la revisa con la tarjeta."
          checked={otroFormato}
          onChange={(e) => {
            setOtroFormato(e.target.checked);
            setErr((x) => ({ ...x, placa: undefined }));
          }}
        />
        <div className="grid gap-4 tablet:grid-cols-2">
          <Field label="Marca" name="marca" defaultValue={v?.marca} error={err.marca} required />
          <Field label="Color" name="color" defaultValue={v?.color} error={err.color} required />
        </div>
      </Panel>
      <Panel title="Tarjeta de propiedad">
        <p className="type-body text-text-secondary">Solo la ve la administración para comprobar la placa. Portería nunca la ve.</p>
        <FileField
          label="Foto de la tarjeta"
          name="tarjeta"
          accept="image/*,.pdf"
          help={fotoNueva ? "La anterior fue rechazada. Sube una nueva." : actual ? "Si no la cambias, se usa la que enviaste." : "Por el lado de la placa"}
          error={err.tarjeta}
          onFile={(f) => {
            setArchivo(f);
            if (f) setErr((x) => ({ ...x, tarjeta: undefined }));
          }}
          required={!actual || fotoNueva}
        />
      </Panel>
      <ActionBar note={mientrasTanto}>
        <Button type="submit" loading={enviando}>
          {fallo ? "Reintentar" : editandoAprobado ? "Guardar cambios" : actual ? "Enviar corrección" : "Enviar a revisión"}
        </Button>
        <ButtonLink href={`/residente/vehiculos?unidad=${unidad}`} variant="ghost">
          Cancelar
        </ButtonLink>
      </ActionBar>
    </form>
  );
}
