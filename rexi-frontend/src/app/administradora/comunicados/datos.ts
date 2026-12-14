/**
 * F8a · Comunicados (A6, C1, C5). Todo es inventado: títulos, textos, fechas y lecturas.
 * Sin comentarios ni respuestas en el MVP 1: para conversar está la PQRS.
 */
import { AHORA, residentes, torres, type Residente } from "@/data";

export type Rol = "todos" | "propietario" | "arrendatario";

export type Audiencia =
  | { tipo: "conjunto"; rol: Rol }
  | { tipo: "torres"; torres: string[]; rol: Rol }
  | { tipo: "unidades"; unidades: string[]; rol: Rol };

export type EstadoComunicado = "publicado" | "programado" | "retirado";

export type Comunicado = {
  id: string;
  titulo: string;
  texto: string;
  adjunto?: string;
  audiencia: Audiencia;
  estado: EstadoComunicado;
  /** Publicado o programado para esta fecha. */
  fecha: string;
  /** Fijo arriba en Inicio hasta esta fecha. */
  importanteHasta?: string;
  editado?: boolean;
  /** Ids de residentes que lo abrieron. */
  leidoPor: string[];
  autor: string;
};

const activos = residentes.filter((r) => r.estadoCuenta === "activo");
const primeros = (n: number) => activos.slice(0, n).map((r) => r.id);

export const comunicadosIniciales: Comunicado[] = [
  {
    id: "com-1",
    titulo: "Corte de agua el Martes 15",
    texto: "La empresa de acueducto suspende el servicio el Martes 15 de Diciembre de 8:00 a 14:00 por mantenimiento de la red. Llenen recipientes con anticipación. Los tanques del conjunto cubren el primer piso.",
    audiencia: { tipo: "conjunto", rol: "todos" },
    estado: "publicado",
    fecha: "2026-12-10T08:00:00-05:00",
    importanteHasta: "2026-12-15",
    leidoPor: primeros(28),
    autor: "Carolina Ruiz",
  },
  {
    id: "com-2",
    titulo: "Pintura de fachada de la Torre B",
    texto: "Desde el Lunes 4 de Enero se pinta la fachada de la Torre B. Durante dos semanas habrá andamios del lado del parqueadero de visitantes.",
    audiencia: { tipo: "torres", torres: ["torre-b"], rol: "todos" },
    estado: "programado",
    fecha: "2026-12-20T09:00:00-05:00",
    leidoPor: [],
    autor: "Carolina Ruiz",
  },
  {
    id: "com-3",
    titulo: "Asamblea ordinaria 2027",
    texto: "La asamblea ordinaria será el Sábado 13 de Marzo a las 9:00 en el salón social. Llega la convocatoria formal con el orden del día y el formato de poder.",
    adjunto: "convocatoria-asamblea.pdf",
    audiencia: { tipo: "conjunto", rol: "propietario" },
    estado: "publicado",
    fecha: "2026-12-05T10:00:00-05:00",
    editado: true,
    leidoPor: primeros(17),
    autor: "Carolina Ruiz",
  },
  {
    id: "com-4",
    titulo: "Horario de la piscina en Diciembre",
    texto: "En Diciembre la piscina abre de Martes a Domingo de 9:00 a 19:00. Los Lunes se cierra para mantenimiento.",
    audiencia: { tipo: "conjunto", rol: "todos" },
    estado: "publicado",
    fecha: "2026-12-01T09:00:00-05:00",
    leidoPor: primeros(36),
    autor: "Carolina Ruiz",
  },
  {
    id: "com-5",
    titulo: "Fumigación de zonas comunes",
    texto: "La fumigación de zonas comunes será el Sábado 28 de Noviembre de 7:00 a 11:00. Mantengan a las mascotas adentro.",
    audiencia: { tipo: "conjunto", rol: "todos" },
    estado: "retirado",
    fecha: "2026-11-25T09:00:00-05:00",
    leidoPor: primeros(9),
    autor: "Carolina Ruiz",
  },
];

export const comunicadoPorId = (id: string) => comunicadosIniciales.find((c) => c.id === id);

const torreDe = (unidadId: string) => `torre-${unidadId[0].toLowerCase()}`;

/** Residentes a los que apunta la audiencia, con o sin cuenta activa. */
export function destinatarios(a: Audiencia): Residente[] {
  return residentes.filter((r) => {
    if (a.rol !== "todos" && r.rol !== a.rol) return false;
    if (a.tipo === "torres") return a.torres.includes(torreDe(r.unidadId));
    if (a.tipo === "unidades") return a.unidades.includes(r.unidadId);
    return true;
  });
}

/** F8: quien no tiene cuenta activa no lo recibe. La administradora le avisa por otro medio. */
export function alcance(a: Audiencia) {
  const todos = destinatarios(a);
  return { alcanzados: todos.filter((r) => r.estadoCuenta === "activo"), noAlcanzados: todos.filter((r) => r.estadoCuenta !== "activo") };
}

const textoRol: Record<Rol, string> = { todos: "", propietario: ", solo propietarios", arrendatario: ", solo arrendatarios" };

export function textoAudiencia(a: Audiencia): string {
  const base =
    a.tipo === "conjunto"
      ? "Todo el conjunto"
      : a.tipo === "torres"
        ? a.torres.map((t) => torres.find((x) => x.id === t)?.nombre ?? t).join(" y ")
        : a.unidades.length <= 3
          ? a.unidades.join(", ")
          : `${a.unidades.length} unidades`;
  return base + textoRol[a.rol];
}

export const textoEstadoComunicado: Record<EstadoComunicado, string> = { publicado: "Publicado", programado: "Programado", retirado: "Retirado" };

/** Lo que ve un residente: publicado, para su audiencia. */
export function comunicadosPara(residenteId: string, lista: Comunicado[] = comunicadosIniciales): Comunicado[] {
  return lista
    .filter((c) => c.estado === "publicado" && destinatarios(c.audiencia).some((r) => r.id === residenteId))
    .toSorted((a, b) => b.fecha.localeCompare(a.fecha));
}

export const esImportante = (c: Comunicado) => Boolean(c.importanteHasta && c.importanteHasta >= AHORA.slice(0, 10));
