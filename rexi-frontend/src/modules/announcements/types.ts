/** E08 Comunicados (A6, C1, C5). Sin comentarios ni respuestas en el MVP 1: para conversar está la PQRS. */
export type AudienceKind = "complex" | "towers" | "units";
export type AudienceRole = "all" | "owner" | "tenant";
export type AnnouncementStatus = "published" | "scheduled" | "withdrawn";

export interface Audience {
  kind: AudienceKind;
  towerIds: string[];
  unitIds: string[];
  role: AudienceRole;
}

/** Cuántos lo reciben (cuenta activa) y cuántos no tienen cuenta activa. */
export interface Reach {
  recipients: number;
  withoutAccount: number;
}

export interface AnnouncementRow {
  id: string;
  title: string;
  status: AnnouncementStatus;
  /** Publicado, o cuándo se publica si está programado. */
  date: string;
  /** Texto ya armado: «Torre B, solo propietarios». */
  audience: string;
  importantUntil: string | null;
  edited: boolean;
  read: number;
  recipients: number;
}

export interface NotReached {
  residentId: string;
  unit: string;
  account: string;
  name: string;
  relation: string;
  phone: string;
}

export interface AnnouncementDetail extends Omit<AnnouncementRow, "audience"> {
  body: string;
  attachment: string | null;
  audienceValue: Audience;
  audience: string;
  author: string;
  notReached: NotReached[];
}

export interface MyAnnouncement {
  id: string;
  title: string;
  body: string;
  attachment: string | null;
  date: string;
  importantUntil: string | null;
  edited: boolean;
  read: boolean;
}

export interface AnnouncementInput extends Audience {
  title: string;
  body: string;
  importantUntil: string | null;
  /** ISO con desfase; null = publicar ahora (o, al editar uno publicado, no cambia). */
  publishAt: string | null;
  attachment: File | null;
  removeAttachment?: boolean;
}

/** Código del 404 de un comunicado retirado: el enlace viejo explica por qué no se ve. */
export const WITHDRAWN_CODE = "comunicado-retirado";
