export type NotificationType =
  | "parcelArrived"
  | "parcelDelivered"
  | "parcelReminder"
  | "announcementPublished"
  | "incidentUrgent"
  | "incidentAttended"
  | "pqrsReceived"
  | "pqrsUpdated"
  | "pqrsDueSoon"
  | "bookingRequested"
  | "bookingDecided"
  | "visitOverdue"
  | "tenantAccess"
  | "feeReceipt"
  | "feeDueSoon"
  | "feeOverdue"
  | "arrearsBlock"
  | "accountSecurity"
  | "vehicleSubmitted"
  | "vehicleReviewed"
  | "visitArrived"
  | "gateAlert"
  | "paymentUpdated"
  | "fineReceived"
  | "fineUpdated"
  | "survey"
  | "maintenanceReceived"
  | "maintenanceResolved";

export type Notificacion = {
  id: string;
  type: NotificationType;
  title: string;
  body: string;
  /** Ruta de la app a la que lleva al abrirla. */
  link: string | null;
  createdAt: string;
  read: boolean;
};

export type NotificacionesPage = { items: Notificacion[]; total: number; unread: number; page: number; pageSize: number };

/** Un renglón por tipo de aviso. `critical`: la app no se puede apagar. */
export type Preferencia = { type: NotificationType; critical: boolean; inApp: boolean; email: boolean; push: boolean };

/** Por dónde se puede avisar además de la app. `devices`: dispositivos de la persona registrados para push. */
export type Canales = { email: boolean; push: boolean; devices: number };
