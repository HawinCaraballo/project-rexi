/** E07 Encomiendas: lo que responde la API (`api/v1/gate/parcels` y `api/v1/me/parcels`). Nunca trae el código de retiro a portería. */
export type ParcelKind = "package" | "envelope" | "document";
export type ParcelDeliveryMethod = "code" | "document";
export type ParcelView = "pending" | "unassigned" | "deliveredToday";

export interface Parcel {
  id: string;
  unitId: string | null;
  unit: string | null;
  kind: ParcelKind;
  sender: string | null;
  recipient: string | null;
  arrivedAt: string;
  reminded: boolean;
  hasPhoto: boolean;
  delivered: {
    deliveryId: string;
    to: string;
    at: string;
    method: ParcelDeliveryMethod;
  } | null;
}

export interface ParcelUnit {
  unitId: string;
  unit: string;
  pending: number;
  codeLocked: boolean;
  attemptsLeft: number;
  people: { id: string; name: string }[];
}

export interface ParcelDelivery {
  id: string;
  unit: string;
  receivedBy: string;
  count: number;
  method: ParcelDeliveryMethod;
}

export interface DeliverParcels {
  unitId: string;
  method: ParcelDeliveryMethod;
  code?: string;
  receivedBy?: string;
  personId?: string;
  document?: string;
}

export interface MyParcels {
  unitId: string;
  pending: { kind: ParcelKind; sender: string | null; arrivedAt: string }[];
  pickupCode: string | null;
}

/** El tipo de la API con las palabras del prototipo (`textoTipo`). */
export const KIND_A_TIPO = {
  package: "paquete",
  envelope: "sobre",
  document: "documento",
} as const;
export const TIPO_A_KIND = {
  paquete: "package",
  sobre: "envelope",
  documento: "document",
} as const;
