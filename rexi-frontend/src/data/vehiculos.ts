/**
 * Vehículos de ejemplo (F3, F5). Placas inventadas: ABC123 para carros y
 * ABC12D para motos. Incluye los casos que portería y la administradora
 * deben ver: por aprobar, con alertas, rechazado, dado de baja y dos placas
 * parecidas para el "¿Quisiste decir…?" de F5.
 */
import { unidades } from "./conjunto";
import { residentePrincipal } from "./residentes";
import type { Vehiculo } from "./tipos";

const MARCAS = ["Renault", "Chevrolet", "Mazda", "Kia", "Toyota", "Suzuki", "Nissan", "Hyundai"];
const COLORES = ["Blanco", "Gris", "Negro", "Rojo", "Azul", "Plata"];
const LETRAS = "BCDFGHJKLMNPRSTVWXYZ";

function placaCarro(i: number): string {
  const a = LETRAS[i % LETRAS.length];
  const b = LETRAS[(i * 3 + 7) % LETRAS.length];
  const c = LETRAS[(i * 7 + 11) % LETRAS.length];
  return `${a}${b}${c}${String(100 + ((i * 37) % 900)).padStart(3, "0")}`;
}

/** Unidades sin carro registrado. */
const SIN_VEHICULO = new Set(["A-102", "A-304", "B-203", "B-502", "B-104"]);

function crearVehiculos(): Vehiculo[] {
  const lista: Vehiculo[] = [];
  let n = 0;
  unidades.forEach((u, i) => {
    if (SIN_VEHICULO.has(u.id)) return;
    n++;
    lista.push({
      id: `veh-${n}`,
      unidadId: u.id,
      residenteId: residentePrincipal(u.id).id,
      tipo: "carro",
      placa: placaCarro(i),
      marca: MARCAS[i % MARCAS.length],
      color: COLORES[i % COLORES.length],
      estado: "aprobado",
      alertas: [],
    });
  });
  return lista;
}

const base = crearVehiculos();

function ajustar(unidadId: string, cambios: Partial<Vehiculo>): void {
  const v = base.find((x) => x.unidadId === unidadId);
  if (v) Object.assign(v, cambios);
}

// Dos placas parecidas en el conjunto, para las sugerencias de F5.
ajustar("A-201", { placa: "JHK123" });
ajustar("B-201", { placa: "JHK128" });

// Por aprobar (F3).
ajustar("B-301", { estado: "por_aprobar" });
// Rechazado con motivo.
ajustar("B-404", { estado: "rechazado", motivoRechazo: "La foto de la tarjeta de propiedad no se lee" });
// Dado de baja: en portería sale "No autorizado: dado de baja".
ajustar("A-502", { estado: "dado_de_baja" });

const extras: Vehiculo[] = [
  // Segundo carro con un solo parqueadero: la alerta informa, no bloquea.
  {
    id: "veh-extra-1",
    unidadId: "A-203",
    residenteId: residentePrincipal("A-203").id,
    tipo: "carro",
    placa: "RTX482",
    marca: "Kia",
    color: "Negro",
    estado: "por_aprobar",
    alertas: ["mas_vehiculos_que_parqueaderos"],
  },
  // Moto de un residente que ya tiene carro.
  {
    id: "veh-extra-2",
    unidadId: "A-104",
    residenteId: residentePrincipal("A-104").id,
    tipo: "moto",
    placa: "KLM45F",
    marca: "Yamaha",
    color: "Azul",
    estado: "aprobado",
    alertas: [],
  },
  // Placa que ya está registrada en otra unidad (A-201): alerta, aprobación una por una.
  {
    id: "veh-extra-3",
    unidadId: "B-402",
    residenteId: residentePrincipal("B-402").id,
    tipo: "carro",
    placa: "JHK123",
    marca: "Mazda",
    color: "Gris",
    estado: "por_aprobar",
    alertas: ["placa_en_otra_unidad"],
  },
];

export const vehiculos: Vehiculo[] = [...base, ...extras];

export function vehiculosPorPlaca(placa: string): Vehiculo[] {
  const buscada = placa.replace(/\s|-/g, "").toUpperCase();
  return vehiculos.filter((v) => v.placa === buscada);
}

export const vehiculosPorAprobar: Vehiculo[] = vehiculos.filter((v) => v.estado === "por_aprobar");
