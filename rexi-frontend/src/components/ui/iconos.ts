import {
  Buildings,
  CalendarBlank,
  Car,
  ChatCircleText,
  Clock,
  Confetti,
  CreditCard,
  Eye,
  Fire,
  Garage,
  Hash,
  IdentificationCard,
  Info,
  ListChecks,
  MapPin,
  Megaphone,
  Money,
  Motorcycle,
  Note,
  Package,
  Phone,
  Receipt,
  Ruler,
  ShieldCheck,
  SoccerBall,
  User,
  UserCircle,
  UsersThree,
  Warehouse,
  ArrowCounterClockwise,
  ArrowRight,
  ChatText,
  ClockCounterClockwise,
  DownloadSimple,
  FileText,
  Handshake,
  Key,
  PaperPlaneTilt,
  UploadSimple,
  Notebook,
  Bank,
  Lightbulb,
  HandCoins,
  Scales,
  SmileyMeh,
  Question,
  PencilSimple,
  Check,
  X,
  XCircle,
  Prohibit,
  CalendarX,
  Trash,
  QrCode,
  HandArrowUp,
  SignOut,
} from "@phosphor-icons/react/ssr";
import type { Icon } from "@phosphor-icons/react";

/**
 * Un dato, un ícono. El mismo dato lleva el mismo ícono en cualquier pantalla, para que se reconozca
 * sin leer la etiqueta. La tabla lo toma del encabezado de la columna; una columna puede pasar su
 * propio ícono (o uno por fila, como el tipo de vehículo o la zona) o `false` para no llevarlo.
 */
const porDato: Record<string, Icon> = {
  Unidad: Buildings,
  Conjunto: Buildings,
  Cuota: Receipt,
  PQRS: ChatCircleText,
  Comunicado: Megaphone,
  "Lo leyeron": Eye,
  // Fechas
  Fecha: CalendarBlank,
  "Fecha límite": CalendarBlank,
  "Fecha de pago": CalendarBlank,
  Fechas: CalendarBlank,
  Radicada: CalendarBlank,
  Registrado: CalendarBlank,
  Cuándo: CalendarBlank,
  Vigencia: CalendarBlank,
  Llegó: CalendarBlank,
  Publicado: CalendarBlank,
  "Se publica": CalendarBlank,
  "Responde antes del": CalendarBlank,
  // Horas y plazos
  Hora: Clock,
  Horario: Clock,
  Entrada: Clock,
  Abrió: Clock,
  Cerró: Clock,
  Plazo: Clock,
  "Sin validar": Clock,
  // Personas
  Personas: UsersThree,
  Capacidad: UsersThree,
  Residente: User,
  Nombre: User,
  Visitante: User,
  Quién: User,
  Para: User,
  Recibió: User,
  Propietario: User,
  Responsable: User,
  Vigilante: User,
  "Reportado por": User,
  "Registrado por": User,
  Usuario: UserCircle,
  Documento: IdentificationCard,
  Teléfono: Phone,
  "Empresa de seguridad": ShieldCheck,
  // Vehículos y espacios
  Vehículo: Car,
  Placa: Car,
  Parqueadero: Garage,
  Parqueaderos: Garage,
  Depósito: Warehouse,
  Área: Ruler,
  Ciudad: MapPin,
  // Dinero
  Valor: Money,
  Monto: Money,
  Pendiente: Money,
  Base: Money,
  "Saldo a favor": Money,
  Extraordinaria: Money,
  "Interés de mora": Money,
  Medio: CreditCard,
  Referencia: Hash,
  Fila: Hash,
  // Notas
  "Qué sigue": Info,
  Nota: Note,
  Motivo: Note,
  Cambio: Note,
  Reglas: ListChecks,
  Regla: ListChecks,
  "Qué es": Package,
};

export function iconoDeDato(dato: string): Icon | undefined {
  return porDato[dato];
}

/** Cada zona común con su ícono. Una zona nueva sin ícono propio usa el calendario de reservas. */
const porZona: Record<string, Icon> = { salon: Confetti, bbq: Fire, cancha: SoccerBall };
export const iconoDeZona = (zonaId: string): Icon => porZona[zonaId] ?? CalendarBlank;

/** Carro o moto: el ícono dice el tipo antes que la placa. */
export const iconoDeVehiculo = (tipo: string): Icon => (tipo === "moto" ? Motorcycle : Car);

/**
 * Punto 4: el título de cada sección (`Panel`) lleva su ícono, como el menú. Solo secciones que agrupan datos;
 * los mensajes («Revisa tu correo», «Tu cuenta ya está activa») y los paneles de portería, que se leen con prisa, van sin ícono.
 */
const porSeccion: Record<string, Icon> = {
  Vehículo: Car,
  Vehículos: Car,
  "Tarjeta de propiedad": IdentificationCard,
  Zona: MapPin,
  Visitante: User,
  Visitantes: UsersThree,
  "Para quién": User,
  Propietario: User,
  "Propietario actual": User,
  "Nuevo propietario": User,
  Arrendatario: User,
  "Núcleo familiar": UsersThree,
  Cuándo: CalendarBlank,
  "Cuándo viene": CalendarBlank,
  "Día y hora": CalendarBlank,
  Periodo: CalendarBlank,
  Horario: Clock,
  Unidad: Buildings,
  Unidades: Buildings,
  "Parqueaderos y depósito": Garage,
  Datos: IdentificationCard,
  Identificación: IdentificationCard,
  "Datos del vigilante": IdentificationCard,
  "Confirma tus datos": IdentificationCard,
  "Autoriza el uso de tus datos": ShieldCheck,
  Contrato: FileText,
  Venta: Handshake,
  Cuenta: UserCircle,
  "Crea tu contraseña": Key,
  "Recuperar la contraseña": Key,
  Historial: ClockCounterClockwise,
  "Estado de cuenta": Money,
  "Cuota de administración": Money,
  "Enviar recibos": PaperPlaneTilt,
  Reglas: ListChecks,
  "Primeros pasos": ListChecks,
  "Siguiente paso": ArrowRight,
  Registro: Notebook,
  "Qué llegó": Package,
  "Qué es": Info,
  Detalles: Info,
  Comunicado: Megaphone,
  "Descarga la plantilla": DownloadSimple,
  "Sube el archivo": UploadSimple,
  "Tu respuesta": ChatText,
};

export function iconoDeSeccion(titulo: string): Icon | undefined {
  return porSeccion[titulo] ?? (/^Unidad [A-Z0-9]/.test(titulo) ? Buildings : undefined);
}

/** Punto 5: cada tipo de PQRS y cada medio de pago con su ícono, para elegir sin leer la etiqueta. */
const porTipoPqrs: Record<string, Icon> = { peticion: Question, queja: SmileyMeh, reclamo: Scales, sugerencia: Lightbulb };
export const iconoDeTipoPqrs = (tipo: string): Icon => porTipoPqrs[tipo] ?? ChatCircleText;
const porMedio: Record<string, Icon> = { transferencia: Bank, consignacion: Receipt, efectivo: HandCoins };
export const iconoDeMedio = (medio: string): Icon => porMedio[medio] ?? Money;

/**
 * Punto 9: un ícono fijo por acción en todo el sistema. Los botones pequeños (acciones de fila)
 * lo toman solos de su primera palabra; las acciones que borran o cancelan además van en rojo.
 * Las frases largas van primero para que «Ver QR» no se lea como «Ver».
 */
const porAccion: [string, Icon, boolean][] = [
  ["Bloquear fechas", CalendarX, false],
  ["Dar de baja", Prohibit, true],
  ["Marcar salida", SignOut, false],
  ["Ver QR", QrCode, false],
  ["Restablecer PIN", Key, false],
  ["Restablecer contraseña", Key, false],
  ["Reactivar", ArrowCounterClockwise, false],
  ["Editar", PencilSimple, false],
  ["Ver", Eye, false],
  ["Revisar", Eye, false],
  ["Aprobar", Check, false],
  ["Rechazar", X, true],
  ["Cancelar", XCircle, true],
  ["Anular", XCircle, true],
  ["Quitar", Trash, true],
  ["Retirar", Trash, true],
  ["Entregar", HandArrowUp, false],
];

/** Primer texto de un botón: «Cancelar <span>la reserva…</span>» da «Cancelar». */
function primerTexto(children: unknown): string {
  if (typeof children === "string") return children.trim();
  if (Array.isArray(children)) {
    const t = children.find((c) => typeof c === "string" && c.trim());
    return typeof t === "string" ? t.trim() : "";
  }
  return "";
}

export function accionDe(children: unknown): { icono: Icon; destructiva: boolean } | undefined {
  const texto = primerTexto(children);
  const hit = porAccion.find(([a]) => texto === a || texto.startsWith(`${a} `));
  return hit ? { icono: hit[1], destructiva: hit[2] } : undefined;
}
