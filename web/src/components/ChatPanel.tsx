import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { documindApi } from '../api/client';
import type { Citation } from '../api/types';

interface ChatTurn {
  id: string;
  question: string;
  answer?: string;
  citations?: Citation[];
  isError?: boolean;
}

interface ChatPanelProps {
  workspaceId: string;
  selectedDocumentId: string | null;
  selectedDocumentName: string | null;
}

export function ChatPanel({ workspaceId, selectedDocumentId, selectedDocumentName }: ChatPanelProps) {
  const [turns, setTurns] = useState<ChatTurn[]>([]);
  const [question, setQuestion] = useState('');

  const askMutation = useMutation({
    mutationFn: (q: string) => documindApi.askQuestion(workspaceId, selectedDocumentId, q),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const trimmed = question.trim();
    if (!trimmed || askMutation.isPending) return;

    const turnId = crypto.randomUUID();
    setTurns((prev) => [...prev, { id: turnId, question: trimmed }]);
    setQuestion('');

    askMutation.mutate(trimmed, {
      onSuccess: (result) => {
        setTurns((prev) =>
          prev.map((t) => (t.id === turnId ? { ...t, answer: result.answer, citations: result.citations } : t)),
        );
      },
      onError: () => {
        setTurns((prev) => prev.map((t) => (t.id === turnId ? { ...t, isError: true } : t)));
      },
    });
  };

  return (
    <div className="flex h-full flex-col">
      <div className="border-b border-slate-200 px-6 py-4">
        <h1 className="text-lg font-semibold text-slate-900">Ask DocuMind</h1>
        <p className="text-sm text-slate-500">
          Scope: <span className="font-medium">{selectedDocumentName ?? 'All documents'}</span>
        </p>
      </div>

      <div className="flex-1 overflow-y-auto px-6 py-4">
        {turns.length === 0 && (
          <p className="text-sm text-slate-400">
            Ask a question about your documents - answers are grounded in retrieved excerpts, with citations.
          </p>
        )}

        <div className="flex flex-col gap-4">
          {turns.map((turn) => (
            <div key={turn.id} className="flex flex-col gap-2">
              <div className="ml-auto max-w-lg rounded-2xl rounded-br-sm bg-indigo-600 px-4 py-2 text-white">
                {turn.question}
              </div>

              {turn.answer ? (
                <div className="max-w-lg rounded-2xl rounded-bl-sm bg-white px-4 py-3 shadow-sm">
                  <p className="whitespace-pre-wrap text-slate-800">{turn.answer}</p>

                  {turn.citations && turn.citations.length > 0 && (
                    <div className="mt-3 flex flex-col gap-2 border-t border-slate-100 pt-3">
                      {turn.citations.map((citation, i) => (
                        <details key={i} className="rounded-lg bg-slate-50 px-3 py-2 text-xs">
                          <summary className="cursor-pointer font-medium text-slate-600">
                            📄 {citation.documentName} (chunk {citation.chunkIndex + 1})
                          </summary>
                          <p className="mt-1 whitespace-pre-wrap text-slate-500">{citation.quote}</p>
                        </details>
                      ))}
                    </div>
                  )}
                </div>
              ) : turn.isError ? (
                <div className="max-w-lg rounded-2xl rounded-bl-sm bg-red-50 px-4 py-3 text-sm text-red-600">
                  Something went wrong asking that question.
                </div>
              ) : (
                <div className="max-w-lg rounded-2xl rounded-bl-sm bg-white px-4 py-3 text-sm text-slate-400 shadow-sm">
                  Thinking...
                </div>
              )}
            </div>
          ))}
        </div>
      </div>

      <form onSubmit={handleSubmit} className="flex gap-2 border-t border-slate-200 p-4">
        <input
          value={question}
          onChange={(e) => setQuestion(e.target.value)}
          placeholder="Ask a question about your documents..."
          className="flex-1 rounded-lg border border-slate-300 px-3 py-2"
        />
        <button
          type="submit"
          disabled={askMutation.isPending || !question.trim()}
          className="rounded-lg bg-indigo-600 px-4 py-2 font-medium text-white transition hover:bg-indigo-700 disabled:opacity-50"
        >
          Send
        </button>
      </form>
    </div>
  );
}
