// Mirrors the DTOs returned by the DocuMind API (System.Text.Json serializes to camelCase).

export interface Workspace {
  id: string;
  name: string;
}

export type DocumentStatus = 'Queued' | 'Parsing' | 'Embedding' | 'Ready' | 'Failed';

export interface DocumentItem {
  id: string;
  fileName: string;
  contentType: string;
  status: DocumentStatus;
  uploadedUtc: string;
  errorMessage: string | null;
}

export interface Citation {
  documentId: string;
  documentName: string;
  chunkIndex: number;
  quote: string;
}

export interface ChatAnswer {
  answer: string;
  citations: Citation[];
}
