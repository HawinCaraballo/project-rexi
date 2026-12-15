/**
 * Vehículos para los wireframes de F3. La base sale de @/data. Aquí se agregan, como
 * *Supuesto*, lo que los datos de ejemplo no traen:
 * - la fecha de registro;
 * - el titular de la tarjeta de propiedad;
 * - la alerta de tarjeta a nombre de otra persona;
 * - tres registros nuevos por aprobar, para que la aprobación en lote tenga sentido.
 */
import { residentePrincipal, residentes, unidadPorId, vehiculos, type Vehiculo } from "@/data";

export type Alerta = "placa_en_otra_unidad" | "mas_vehiculos_que_parqueaderos" | "tarjeta_otro_nombre" | "sin_parqueadero" | "placa_otro_formato";

/** Supuesto: quién lo registró. La importación inicial (M16) o el residente desde la app. */
export type Origen = "residente" | "importacion";

export type VehiculoAdmin = Omit<Vehiculo, "alertas"> & {
  alertas: Alerta[];
  registrado: string;
  titular: string;
  origen: Origen;
  /** Reenviado por el residente tras corregir un rechazo (F3): fecha y motivo del rechazo anterior. */
  corregido?: { fecha: string; motivo: string };
  /** Dado de baja: a mano por la administración o solo, al cerrarse el acceso del arrendatario (F6). */
  baja?: { fecha: string; por: "administracion" | "fin-contrato" };
};

const nuevos: Vehiculo[] = [
  { id: "veh-sup-1", unidadId: "B-203", residenteId: residentePrincipal("B-203").id, tipo: "carro", placa: "PQR715", marca: "Renault", color: "Blanco", estado: "por_aprobar", alertas: [] },
  { id: "veh-sup-2", unidadId: "A-401", residenteId: residentePrincipal("A-401").id, tipo: "moto", placa: "TUV28G", marca: "Honda", color: "Rojo", estado: "por_aprobar", alertas: [] },
  { id: "veh-sup-3", unidadId: "B-104", residenteId: residentePrincipal("B-104").id, tipo: "carro", placa: "WXY904", marca: "Chevrolet", color: "Gris", estado: "por_aprobar", alertas: [] },
  // Unidad sin parqueadero asignado (Supuesto: B-502 lo cedió).
  { id: "veh-sup-4", unidadId: "B-502", residenteId: residentePrincipal("B-502").id, tipo: "carro", placa: "GHJ318", marca: "Suzuki", color: "Plata", estado: "por_aprobar", alertas: [] },
  // Reenviado tras corregir un rechazo.
  { id: "veh-sup-5", unidadId: "A-304", residenteId: residentePrincipal("A-304").id, tipo: "carro", placa: "NBV562", marca: "Toyota", color: "Blanco", estado: "por_aprobar", alertas: [] },
  // Placa con formato no estándar (M17): la escribió el residente con «Mi placa tiene otro formato».
  { id: "veh-sup-6", unidadId: "A-102", residenteId: residentePrincipal("A-102").id, tipo: "carro", placa: "AB123CD", marca: "Ford", color: "Azul", estado: "por_aprobar", alertas: [] },
  // Dado de baja solo al cerrarse el acceso del arrendatario de A-504 (F6).
  { id: "veh-sup-7", unidadId: "A-504", residenteId: "res-a-A-504", tipo: "moto", placa: "QWE48K", marca: "Bajaj", color: "Negro", estado: "dado_de_baja", alertas: [] },
];

/** Supuesto: unidades sin parqueadero asignado en el prototipo. */
/** Una sola fuente: los parqueaderos asignados de la unidad en `@/data` (B-502 no tiene). */
export const parqueaderosDe = (unidadId: string): string[] => unidadPorId(unidadId)?.parqueaderos ?? [];

/** Supuesto: placas fuera del formato colombiano (carro ABC123, moto ABC12D). */
const OTRO_FORMATO = new Set(["veh-sup-6"]);

const corregidos: Record<string, { fecha: string; motivo: string }> = {
  "veh-sup-5": { fecha: "2026-12-10", motivo: "La foto de la tarjeta de propiedad no se lee" },
};

const bajas: Record<string, { fecha: string; por: "administracion" | "fin-contrato" }> = {
  "veh-sup-7": { fecha: "2026-11-30", por: "fin-contrato" },
};

/** Supuesto: fechas de registro de los que esperan aprobación y titulares distintos del residente. */
const registro: Record<string, string> = {
  "veh-extra-1": "2026-12-08",
  "veh-extra-3": "2026-12-10",
  "veh-sup-1": "2026-12-09",
  "veh-sup-2": "2026-12-10",
  "veh-sup-3": "2026-12-11",
  "veh-sup-4": "2026-12-07",
  "veh-sup-5": "2026-12-03",
  "veh-sup-6": "2026-12-10",
  "veh-sup-7": "2026-08-04",
};
const otroTitular: Record<string, string> = { "veh-sup-3": "Leasing Ficticio S. A." };

export const textoAlerta: Record<Alerta, string> = {
  placa_en_otra_unidad: "Placa ya registrada en otra unidad",
  mas_vehiculos_que_parqueaderos: "La unidad tiene más vehículos que parqueaderos",
  tarjeta_otro_nombre: "La tarjeta está a nombre de otra persona",
  sin_parqueadero: "La unidad no tiene parqueadero asignado",
  placa_otro_formato: "Placa con otro formato. Compárala con la tarjeta",
};

export const textoOrigen: Record<Origen, string> = { residente: "Residente", importacion: "Importación" };

export const textoEstado: Record<Vehiculo["estado"], string> = {
  por_aprobar: "Por aprobar",
  aprobado: "Aprobado",
  rechazado: "Rechazado",
  dado_de_baja: "Dado de baja",
};

export const textoTipo = { carro: "Carro", moto: "Moto" } as const;

function completar(v: Vehiculo): VehiculoAdmin {
  const titular = otroTitular[v.id] ?? residentes.find((r) => r.id === v.residenteId)?.nombre ?? "";
  const alertas: Alerta[] = [...v.alertas];
  if (otroTitular[v.id]) alertas.push("tarjeta_otro_nombre");
  if (!parqueaderosDe(v.unidadId).length) alertas.push("sin_parqueadero");
  if (OTRO_FORMATO.has(v.id)) alertas.push("placa_otro_formato");
  const registrado = registro[v.id] ?? "2026-10-15";
  // Supuesto: lo que llegó el 15 de Octubre entró con la importación inicial; lo demás, desde la app.
  const origen: Origen = registrado === "2026-10-15" ? "importacion" : "residente";
  const baja = bajas[v.id] ?? (v.estado === "dado_de_baja" ? { fecha: "2026-11-18", por: "administracion" as const } : undefined);
  return { ...v, alertas, titular, registrado, origen, corregido: corregidos[v.id], baja };
}

export const vehiculosAdmin: VehiculoAdmin[] = [...vehiculos, ...nuevos].map(completar);

/** `lista`: los vehículos del almacén de la demo (`useDemo().vehiculos`); sin ella, los de ejemplo. */
export function vehiculoPorId(id: string, lista: VehiculoAdmin[] = vehiculosAdmin): VehiculoAdmin | undefined {
  return lista.find((v) => v.id === id);
}

export function vehiculosDeUnidad(unidadId: string, lista: VehiculoAdmin[] = vehiculosAdmin): VehiculoAdmin[] {
  return lista.filter((v) => v.unidadId === unidadId);
}

/** Motivos de rechazo (F3). El residente los ve tal cual. */
export const motivosRechazo = [
  "La foto de la tarjeta de propiedad no se lee",
  "La placa no coincide con la tarjeta",
  "La tarjeta es de otro vehículo",
];

/** Motivos que obligan a subir una foto nueva de la tarjeta al corregir. */
export const pidenFotoNueva = [motivosRechazo[0], motivosRechazo[2]];

/** Mientras no se aprueba, el residente entra igual: nunca se le niega la entrada (regla A1, F5). */
export const mientrasTanto = "Mientras la administración lo revisa, en portería te identifican por tu nombre y unidad.";

/** Carro ABC123 o moto ABC12D, sin espacios ni guiones. */
export function placaValida(tipo: "carro" | "moto", placa: string): boolean {
  return tipo === "carro" ? /^[A-Z]{3}\d{3}$/.test(placa) : /^[A-Z]{3}\d{2}[A-Z]$/.test(placa);
}

export const limpiarPlaca = (p: string) => p.replace(/[\s-]/g, "").toUpperCase();

/** Estados que ocupan la placa y el parqueadero: lo rechazado y lo dado de baja ya no cuentan. */
const activo = (v: VehiculoAdmin) => v.estado === "por_aprobar" || v.estado === "aprobado";

/**
 * Completa un vehículo que el residente registra o corrige desde la app (demo): queda por aprobar,
 * registrado por el residente y con las alertas calculadas contra `lista` (los del almacén).
 * La alerta de tarjeta a otro nombre no se calcula: en el prototipo no se lee la tarjeta.
 */
export function vehiculoDelResidente(
  datos: Pick<Vehiculo, "id" | "unidadId" | "residenteId" | "tipo" | "placa" | "marca" | "color">,
  opciones: { registrado: string; titular: string; otroFormato?: boolean; corregido?: { fecha: string; motivo: string } },
  lista: VehiculoAdmin[] = vehiculosAdmin,
): VehiculoAdmin {
  const otros = lista.filter((x) => x.id !== datos.id && activo(x));
  const parqueaderos = parqueaderosDe(datos.unidadId);
  const enUnidad = otros.filter((x) => x.unidadId === datos.unidadId).length + 1;
  const alertas: Alerta[] = [];
  if (otros.some((x) => x.placa === datos.placa && x.unidadId !== datos.unidadId)) alertas.push("placa_en_otra_unidad");
  if (parqueaderos.length && enUnidad > parqueaderos.length) alertas.push("mas_vehiculos_que_parqueaderos");
  if (!parqueaderos.length) alertas.push("sin_parqueadero");
  if (opciones.otroFormato || !placaValida(datos.tipo, datos.placa)) alertas.push("placa_otro_formato");
  return {
    ...datos,
    estado: "por_aprobar",
    alertas,
    registrado: opciones.registrado,
    titular: opciones.titular,
    origen: "residente",
    corregido: opciones.corregido,
  };
}

/** Alertas que calcula el backend, con el nombre del prototipo. «Tarjeta a otro nombre» aún no se calcula (*Dato pendiente*). */
export const deAlertaApi: Record<"plateInOtherUnit" | "moreVehiclesThanParking" | "noParking" | "otherFormat", Alerta> = {
  plateInOtherUnit: "placa_en_otra_unidad",
  moreVehiclesThanParking: "mas_vehiculos_que_parqueaderos",
  noParking: "sin_parqueadero",
  otherFormat: "placa_otro_formato",
};
