import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { documindApi } from './api/client';
import { DocumentLibrary } from './components/DocumentLibrary';
import { ChatPanel } from './components/ChatPanel';

function App() {
  const [selectedDocumentId, setSelectedDocumentId] = useState<string | null>(null);

  const workspaceQuery = useQuery({
    queryKey: ['workspace'],
    queryFn: () => documindApi.getWorkspace(),
  });

  const documentsQuery = useQuery({
    queryKey: ['documents', workspaceQuery.data?.id],
    queryFn: () => documindApi.getDocuments(workspaceQuery.data!.id),
    enabled: Boolean(workspaceQuery.data),
  });

  if (workspaceQuery.isLoading) {
    return <div className="flex h-screen items-center justify-center text-slate-400">Loading...</div>;
  }

  if (workspaceQuery.isError || !workspaceQuery.data) {
    return (
      <div className="flex h-screen items-center justify-center text-slate-500">
        Couldn't reach the DocuMind API. Is the backend running?
      </div>
    );
  }

  const selectedDocumentName =
    documentsQuery.data?.find((d) => d.id === selectedDocumentId)?.fileName ?? null;

  return (
    <div className="flex h-screen">
      <aside className="w-80 shrink-0 border-r border-slate-200 bg-white">
        <DocumentLibrary
          workspaceId={workspaceQuery.data.id}
          selectedDocumentId={selectedDocumentId}
          onSelectDocument={setSelectedDocumentId}
        />
      </aside>

      <main className="flex-1 bg-slate-50">
        <ChatPanel
          workspaceId={workspaceQuery.data.id}
          selectedDocumentId={selectedDocumentId}
          selectedDocumentName={selectedDocumentName}
        />
      </main>
    </div>
  );
}

export default App;
