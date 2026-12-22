/**
 * Tipos de los datos de ejemplo del prototipo de Rexi.
 *
 * Reglas tomadas de brief.md y de 02-plan/flows/ (F1, F2, F4 y F5).
 * Los montos van en pesos colombianos (COP), enteros y sin decimales.
 * Las fechas van en ISO 8601 con la zona de Bogotá (-05:00).
 */

/** Fecha y hora ISO 8601, p. ej. "2026-12-11T10:00:00-05:00". */
export type FechaISO = string;
/** Solo fecha, p. ej. "2026-12-15". */
export type Dia = string;
/** Periodo de cobro "AAAA-MM", p. ej. "2026-12". */
export type Periodo = string;

// ── Conjunto y reglas (F1, F9 · A8) ─────────────────────────────────────

export type MetodoCuota = "coeficiente" | "fija";

/** Panel de reglas por conjunto (A8). Las reglas riesgosas vienen apagadas. */
export interface ReglasConjunto {
  /** Bloquear reservas de zonas comunes por mora. */
  bloquearReservasPorMora: boolean;
  /** Bloquear el registro de visitantes por mora (riesgosa, apagada por defecto). */
  bloquearVisitantesPorMora: boolean;
  /** Mostrar en portería la nota "Comunicarse con la administración" (riesgosa, apagada por defecto). */
  mostrarNotaMoraEnPorteria: boolean;
  /** Los bloqueos aplican desde N cuotas vencidas (2 por defecto). */
  cuotasVencidasParaBloqueo: number;
  /** Días de aviso al residente antes de aplicar un bloqueo (5). */
  diasAvisoPrevioBloqueo: number;
  /** Interés simple mensual de mora, en porcentaje. Nunca compuesto. */
  tasaInteresMoraMensual: number;
  /** Duración máxima de una visita, en horas (24). */
  duracionMaximaVisitaHoras: number;
  /** Cupos de parqueadero para visitantes, sin cobro. */
  cupoParqueaderoVisitantes: number;
  /** El conjunto exige documento al visitante. */
  exigirDocumentoVisitante: boolean;
}

export interface Conjunto {
  id: string;
  nombre: string;
  /** NIT inventado. */
  nit: string;
  direccion: string;
  ciudad: string;
  metodoCuota: MetodoCuota;
  /** Presupuesto anual aprobado por la asamblea (F1, corrección H09). */
  presupuestoAnual: number;
  /** Día del mes en que vence la cuota. */
  diaLimitePago: number;
  reglas: ReglasConjunto;
}

export interface Torre {
  id: string;
  conjuntoId: string;
  nombre: string;
  pisos: number;
}

export interface Unidad {
  /** Torre + número, p. ej. "A-101". Es la llave de la re-importación (F1). */
  id: string;
  torreId: string;
  numero: string;
  piso: number;
  areaM2: number;
  /** Coeficiente de la unidad, en porcentaje. La suma del conjunto da 100 %. */
  coeficiente: number;
  /** Coeficiente del parqueadero privado, si lo tiene (F1, corrección H09). */
  coeficienteParqueadero: number;
  /** Coeficiente del depósito, si lo tiene (F1, corrección H09). */
  coeficienteDeposito: number;
  parqueaderosAsignados: number;
  /** Identificación de los parqueaderos, p. ej. ["P-12"]. */
  parqueaderos: string[];
  deposito?: string;
}

// ── Residentes (F6) ─────────────────────────────────────────────────────

export type RolResidente = "propietario" | "arrendatario";
export type EstadoCuentaUsuario = "invitado" | "activo" | "revocado";

export interface Residente {
  id: string;
  unidadId: string;
  rol: RolResidente;
  nombre: string;
  /** Documento inventado. */
  documento: string;
  /** Correo en el dominio reservado example.com. */
  correo: string;
  /** Teléfono inventado. */
  telefono: string;
  estadoCuenta: EstadoCuentaUsuario;
  /** El propietario que no vive en la unidad (la arrienda). */
  viveEnLaUnidad: boolean;
  /** Solo arrendatarios: fin del contrato (F6). */
  finContrato?: Dia;
}

// ── Cuotas y pagos (F2) ─────────────────────────────────────────────────

/** Generar y enviar son dos pasos (F2, corrección UX 7). */
export type EstadoCuota = "borrador" | "enviada" | "anulada";

export interface Cuota {
  id: string;
  unidadId: string;
  periodo: Periodo;
  fechaLimite: Dia;
  /** Coeficiente × presupuesto anual ÷ 12. */
  valorBase: number;
  valorParqueadero: number;
  valorDeposito: number;
  valorExtraordinaria: number;
  /** Con qué extraordinarias se armó ese valor (cada una por su nombre). Solo la API lo trae. */
  extraordinarias?: { nombre: string; valor: number }[];
  /** Multas firmes que entraron a esta cuota, cada una por su falta. Solo la API lo trae. */
  multas?: { falta: string; valor: number }[];
  valorMultas?: number;
  /** Canon de zonas comunes; cada reserva con su zona y fecha. Solo la API lo trae. */
  zonasComunes?: { zona: string; fecha: string; valor: number }[];
  valorZonasComunes?: number;
  /** Interés simple sobre cuotas vencidas, calculado al generar. */
  interesMora: number;
  saldoAFavorAplicado: number;
  total: number;
  estado: EstadoCuota;
  generadaEl: FechaISO;
  enviadaEl?: FechaISO;
}

export type MedioPago = "transferencia" | "consignacion" | "efectivo";

/**
 * - aplicado: la administradora lo registró o validó; afecta el saldo.
 * - en_validacion: comprobante del residente pendiente; suspende los bloqueos (H04).
 * - rechazado: comprobante rechazado con motivo; los bloqueos vuelven.
 * - anulado: registrado por error; se anula con motivo, nunca se borra.
 */
export type EstadoPago = "aplicado" | "en_validacion" | "rechazado" | "anulado";

export type OrigenPago = "registro_administradora" | "comprobante_residente" | "pasarela";

export interface Pago {
  id: string;
  unidadId: string;
  /** Cuotas a las que se aplica, de la más antigua a la más reciente. */
  cuotaIds: string[];
  monto: number;
  fecha: Dia;
  medio: MedioPago;
  referencia: string;
  origen: OrigenPago;
  estado: EstadoPago;
  /** Quien reportó el comprobante (puede ser el arrendatario). */
  reportadoPor?: string;
  motivo?: string;
}

/** Estado de cuenta resumido de una unidad. */
export type EstadoCuenta = "pagado" | "pendiente" | "pago_en_validacion" | "en_mora";

export interface ResumenCuenta {
  unidadId: string;
  estado: EstadoCuenta;
  saldoPendiente: number;
  saldoAFavor: number;
  cuotasVencidas: number;
  /** Bloqueos por mora vigentes según las reglas del conjunto. */
  bloqueosActivos: boolean;
  /** Hay un pago en validación que suspende los bloqueos. */
  bloqueosSuspendidos: boolean;
}

// ── Vehículos (F3, F5) ──────────────────────────────────────────────────

export type TipoVehiculo = "carro" | "moto";
export type EstadoVehiculo = "por_aprobar" | "aprobado" | "rechazado" | "dado_de_baja";
export type AlertaVehiculo = "placa_en_otra_unidad" | "mas_vehiculos_que_parqueaderos";

export interface Vehiculo {
  id: string;
  unidadId: string;
  residenteId: string;
  tipo: TipoVehiculo;
  /** Placa inventada, sin espacios: ABC123 (carro) o ABC12D (moto). */
  placa: string;
  marca: string;
  color: string;
  estado: EstadoVehiculo;
  alertas: AlertaVehiculo[];
  motivoRechazo?: string;
}

// ── Visitas con QR (F4, F5) ─────────────────────────────────────────────

export type TipoVisita = "puntual" | "frecuente";
/** 0 = Domingo … 6 = Sábado. */
export type DiaSemana = 0 | 1 | 2 | 3 | 4 | 5 | 6;

export interface FranjaFrecuente {
  dias: DiaSemana[];
  /** "HH:MM" */
  desde: string;
  hasta: string;
  fechaFin?: Dia;
}

export interface Visita {
  id: string;
  /** Un QR de otro conjunto da "No autorizado: QR de otro conjunto" en portería. */
  conjuntoId: string;
  unidadId: string;
  residenteId: string;
  tipo: TipoVisita;
  nombreVisitante: string;
  documentoVisitante?: string;
  placa?: string;
  /** Contenido del QR, inventado. */
  codigoQR: string;
  /** Código corto bajo el QR, para cuando la caseta no tiene cámara. */
  codigoCorto: string;
  /** Puntual: inicio de la visita. Frecuente: fecha de alta. */
  inicio: FechaISO;
  /** Puntual: inicio + duración (≤ 24 h). */
  fin?: FechaISO;
  franja?: FranjaFrecuente;
  cancelada: boolean;
  entrada?: FechaISO;
  salida?: FechaISO;
}

/** Lo que portería ve al escanear el QR (F4 · B1). */
export type EstadoQR =
  | "vigente"
  | "aun_no_vigente"
  | "fuera_de_horario"
  | "vencido"
  | "cancelado"
  | "otro_conjunto";
