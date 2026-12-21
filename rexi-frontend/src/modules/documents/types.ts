/** Biblioteca de documentos del conjunto (openspec/changes/chatbot-reglamento). Espejo de rexi-backend › Rexi.Application/Knowledge. */
export type DocumentKind = "regulation" | "manual" | "minutes" | "other";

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
