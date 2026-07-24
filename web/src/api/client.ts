import axios from 'axios';
import type { ChatAnswer, DocumentItem, Workspace } from './types';

const baseURL = import.meta.env.VITE_API_BASE_URL;

export const apiClient = axios.create({ baseURL });

export const documindApi = {
  getWorkspace: () => apiClient.get<Workspace>('/api/workspace').then((r) => r.data),

  getDocuments: (workspaceId: string) =>
    apiClient.get<DocumentItem[]>('/api/documents', { params: { workspaceId } }).then((r) => r.data),

  getDocument: (workspaceId: string, documentId: string) =>
    apiClient.get<DocumentItem>(`/api/documents/${documentId}`, { params: { workspaceId } }).then((r) => r.data),

  uploadDocument: (workspaceId: string, file: File) => {
    const form = new FormData();
    form.append('file', file);
    return apiClient
      .post<DocumentItem>('/api/documents', form, { params: { workspaceId } })
      .then((r) => r.data);
  },

  askQuestion: (workspaceId: string, documentId: string | null, question: string) =>
    apiClient
      .post<ChatAnswer>('/api/chat/ask', { documentId, question }, { params: { workspaceId } })
      .then((r) => r.data),
};
