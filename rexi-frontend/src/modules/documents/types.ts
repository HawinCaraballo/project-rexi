import type { ApiError } from "@/types/api";

/** Biblioteca de documentos del conjunto (openspec/changes/chatbot-reglamento). Espejo de rexi-backend › Rexi.Application/Knowledge. */
export type DocumentKind = "regulation" | "manual" | "minutes" | "other";

/** Preparación del documento para el bot: pendiente, lista, o sin texto que leer (PDF escaneado). */
export type IndexStatus = "pending" | "ready" | "unreadable";

export interface DocumentRow {
  id: string;
  title: string;
  kind: DocumentKind;
  version: string;
  effectiveFrom: string;
  fileName: string;
  sizeBytes: number;
  uploadedAt: string;
  retired: boolean;
  versions: number;
  index: IndexStatus;
}

export interface DocumentVersion {
  id: string;
  version: string;
  effectiveFrom: string;
  fileName: string;
  sizeBytes: number;
  uploadedAt: string;
  uploadedBy: string;
  current: boolean;
  index: IndexStatus;
}

export interface DocumentDetail {
  document: DocumentRow;
  versions: DocumentVersion[];
}

/** Lo que ve el residente: solo lo vigente. */
export interface MyDocument {
  id: string;
  title: string;
  kind: DocumentKind;
  version: string;
  effectiveFrom: string;
  sizeBytes: number;
}

// Bot del reglamento. Espejo de AssistantContracts.cs.

export interface AssistantStatus {
  available: boolean;
  dailyLimit: number;
  remaining: number;
  /** Cuándo vuelve a tener todas las preguntas. */
  resetsAt: string;
  complexes: { id: string; name: string }[];
}

export interface Citation {
  documentId: string;
  title: string;
  version: string;
  section: string | null;
  page: number;
}

export interface AssistantReply {
  kind: "answered" | "notFound" | "personalData";
  /** Solo viene cuando hay respuesta. */
  answer: string | null;
  citations: Citation[];
  remaining: number;
}

/** El 429 del límite diario. */
export interface AssistantLimitError extends ApiError {
  resetsAt: string;
}

export interface UnansweredQuestions {
  assistantAvailable: boolean;
  questions: { id: string; text: string; askedOn: string }[];
}
