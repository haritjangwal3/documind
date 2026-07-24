import { useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { documindApi } from '../api/client';
import type { DocumentItem, DocumentStatus } from '../api/types';

const STATUS_STYLES: Record<DocumentStatus, string> = {
  Queued: 'bg-slate-200 text-slate-600',
  Parsing: 'bg-amber-100 text-amber-700',
  Embedding: 'bg-amber-100 text-amber-700',
  Ready: 'bg-emerald-100 text-emerald-700',
  Failed: 'bg-red-100 text-red-700',
};

const IN_PROGRESS_STATUSES: DocumentStatus[] = ['Queued', 'Parsing', 'Embedding'];

interface DocumentLibraryProps {
  workspaceId: string;
  selectedDocumentId: string | null;
  onSelectDocument: (documentId: string | null) => void;
}

export function DocumentLibrary({ workspaceId, selectedDocumentId, onSelectDocument }: DocumentLibraryProps) {
  const queryClient = useQueryClient();
  const fileInputRef = useRef<HTMLInputElement>(null);
  const [isDraggingOver, setIsDraggingOver] = useState(false);

  const documentsQuery = useQuery({
    queryKey: ['documents', workspaceId],
    queryFn: () => documindApi.getDocuments(workspaceId),
    refetchInterval: (query) =>
      query.state.data?.some((d) => IN_PROGRESS_STATUSES.includes(d.status)) ? 1000 : false,
  });

  const uploadMutation = useMutation({
    mutationFn: (file: File) => documindApi.uploadDocument(workspaceId, file),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['documents', workspaceId] }),
  });

  const handleFiles = (files: FileList | null) => {
    const file = files?.[0];
    if (file) {
      uploadMutation.mutate(file);
    }
  };

  return (
    <div className="flex h-full flex-col">
      <div className="border-b border-slate-200 p-4">
        <h2 className="text-sm font-semibold text-slate-500 uppercase tracking-wide">Documents</h2>

        <div
          onDragOver={(e) => {
            e.preventDefault();
            setIsDraggingOver(true);
          }}
          onDragLeave={() => setIsDraggingOver(false)}
          onDrop={(e) => {
            e.preventDefault();
            setIsDraggingOver(false);
            handleFiles(e.dataTransfer.files);
          }}
          onClick={() => fileInputRef.current?.click()}
          className={`mt-3 flex cursor-pointer flex-col items-center justify-center rounded-lg border-2 border-dashed px-4 py-6 text-center text-sm transition ${
            isDraggingOver ? 'border-indigo-400 bg-indigo-50' : 'border-slate-300 hover:border-slate-400'
          }`}
        >
          <span className="text-slate-600">
            {uploadMutation.isPending ? 'Uploading...' : 'Drop a file here, or click to browse'}
          </span>
          <span className="mt-1 text-xs text-slate-400">.txt, .md, .docx (max 10 MB)</span>
        </div>
        <input
          ref={fileInputRef}
          type="file"
          accept=".txt,.md,.docx"
          className="hidden"
          onChange={(e) => handleFiles(e.target.files)}
        />

        {uploadMutation.isError && (
          <p className="mt-2 text-xs text-red-600">Upload failed - check the file type and size.</p>
        )}
      </div>

      <div className="flex-1 overflow-y-auto p-2">
        <button
          onClick={() => onSelectDocument(null)}
          className={`mb-1 w-full rounded-lg px-3 py-2 text-left text-sm transition ${
            selectedDocumentId === null ? 'bg-indigo-50 font-medium text-indigo-700' : 'hover:bg-slate-100'
          }`}
        >
          All documents
        </button>

        {documentsQuery.data?.map((doc) => (
          <DocumentRow
            key={doc.id}
            document={doc}
            isSelected={selectedDocumentId === doc.id}
            onSelect={() => onSelectDocument(doc.id)}
          />
        ))}

        {documentsQuery.isSuccess && documentsQuery.data.length === 0 && (
          <p className="px-3 py-2 text-sm text-slate-400">No documents yet.</p>
        )}
      </div>
    </div>
  );
}

function DocumentRow({
  document,
  isSelected,
  onSelect,
}: {
  document: DocumentItem;
  isSelected: boolean;
  onSelect: () => void;
}) {
  return (
    <button
      onClick={onSelect}
      title={document.errorMessage ?? undefined}
      className={`mb-1 flex w-full items-center justify-between gap-2 rounded-lg px-3 py-2 text-left text-sm transition ${
        isSelected ? 'bg-indigo-50 font-medium text-indigo-700' : 'hover:bg-slate-100'
      }`}
    >
      <span className="truncate">{document.fileName}</span>
      <span className={`shrink-0 rounded-full px-2 py-0.5 text-xs ${STATUS_STYLES[document.status]}`}>
        {document.status}
      </span>
    </button>
  );
}
