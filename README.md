# DocuMind

An AI-powered document Q&A assistant — portfolio project pairing a .NET Clean Architecture
backend with Claude (via the official Anthropic .NET SDK) and a React + TypeScript frontend. See
[`project-plans/02-ai-document-assistant.md`](../project-plans/02-ai-document-assistant.md) for
the original planning doc.

This build is a **runnable vertical slice**, not the full feature list from the plan: upload a
document → background ingestion (parse → chunk → embed) → ask a question → get an answer grounded
in retrieved excerpts, with citations back to the source document.

## Stack

- **Backend:** .NET 9, Minimal API, Clean Architecture (`Domain` → `Application` → `Infrastructure`/`Api`),
  CQRS + pipeline behaviors via MediatR, FluentValidation, EF Core + PostgreSQL, official **Anthropic .NET SDK**
- **Frontend:** React 19 + TypeScript, Vite, TanStack Query, Tailwind CSS
- **Infra:** Docker Compose (Postgres + Api + Web), EF Core migrations

## Quick start (Docker)

```bash
# Optional but recommended: get real Claude-generated answers instead of the
# graceful-degradation fallback (see "About the AI integration" below).
export ANTHROPIC_API_KEY=sk-ant-...

docker compose up --build
```

- Web app: http://localhost:5174
- Api + Swagger: http://localhost:5090/swagger
- Postgres: localhost:5432 (`documind` / `documind` / `documind_dev_password`)

On first run, the Api applies EF Core migrations and seeds a sample "employee handbook" document
(already `Ready`) so there's something to ask questions about immediately. Try: *"How many PTO
days do I get?"* or *"What's the remote work policy?"*

## About the AI integration

Answer synthesis calls **Claude Opus** (`claude-opus-4-8`) via the official `Anthropic` NuGet
package, using adaptive thinking and structured output (a JSON schema forcing `{answer,
citedSourceNumbers}`) so citations are reported by source number rather than the model inventing
quotes or IDs - see `DocuMind.Infrastructure/Chat/AnthropicChatCompletionService.cs`.

**No `ANTHROPIC_API_KEY` is bundled** - the SDK reads it from the environment automatically. Two things happen depending on whether it's set:

- **Set:** questions get real, grounded, cited answers from Claude.
- **Unset (or the API call fails for any reason):** the endpoint still returns `200 OK` with an
  explanatory answer and the raw retrieved excerpts as citations, instead of failing the request.
  This means the whole app - upload, ingestion, retrieval, the UI - is fully demoable without a
  key; only the final answer-synthesis step degrades.

### Embeddings are a deliberate stand-in, not a real model

Anthropic doesn't offer an embeddings endpoint (Claude is chat-only). Rather than wiring up a
second provider/API key for this portfolio build, retrieval uses a small **dependency-free
hashing-trick embedder** (`DocuMind.Domain/Services/TextEmbedder.cs`): tokens are hashed into a
fixed-size bag-of-words vector, L2-normalized, and ranked by cosine similarity. It captures lexical
overlap well enough to demonstrate the full retrieval pipeline end-to-end with zero external
dependencies. Swapping in a real embedding model (Voyage AI - Anthropic's recommended pairing - or
OpenAI's embeddings API) means writing one new `IEmbeddingService` implementation in
`Infrastructure`; nothing above that interface changes.

## Local development (without Docker)

Requires a local PostgreSQL instance. Create a database/role matching
`src/DocuMind.Api/appsettings.Development.json`'s connection string (`documind_dev` / `documind` /
`documind_dev_password`), or edit that file to point at your own instance.

```bash
# Backend
export ANTHROPIC_API_KEY=sk-ant-...   # optional - see above
dotnet run --project src/DocuMind.Api
# → http://localhost:5090 (also applies migrations + seeds on startup)

# Frontend (separate terminal)
cd web
npm install
npm run dev
# → http://localhost:5174
```

### Running without a real Postgres at all

Set `Testing__UseInMemoryDatabase=true` as an environment variable before `dotnet run` to swap EF
Core's InMemory provider in for Npgsql - the same flag the integration test suite uses. Data won't
persist across restarts, but every endpoint works.

## Tests

```bash
dotnet test
```

39 tests across three projects:

- **`DocuMind.Domain.Tests`** — pure unit tests for `TextChunker`, `TextEmbedder`, and
  `VectorSimilarity`, with no infrastructure dependencies.
- **`DocuMind.Application.Tests`** — MediatR command/query handlers against EF Core's InMemory
  provider, with `IEmbeddingService`/`IChatCompletionService` mocked so retrieval ranking and
  citation-mapping logic are verified precisely (fixed embeddings, deterministic ranking).
- **`DocuMind.Api.Tests`** — full HTTP-level integration tests via `WebApplicationFactory`,
  covering upload → background ingestion → status polling → ask → citations, with a fake
  `IChatCompletionService` standing in for Claude (no network access or API key needed to run the
  suite).

## Architecture notes

- **Clean Architecture / SOLID:** `Domain` has zero dependencies. `Application` defines interfaces
  (`IApplicationDbContext`, `IEmbeddingService`, `IChatCompletionService`, `IDocumentTextExtractor`,
  `IIngestionQueue`) that `Infrastructure` implements - Dependency Inversion, not just a folder
  convention. Swapping the embedding provider, the LLM, or the parser set never touches a
  command/query handler.
- **Retrieval logic** (`VectorSimilarity.TopK`, cosine similarity) and **chunking**
  (`TextChunker`, paragraph-packing with overlap) live in `Domain` as pure functions - fully unit
  tested without a database or an embedding model.
- **Citation mapping:** retrieved chunks are numbered `[Source 1]`, `[Source 2]`, ... in the
  prompt; Claude is asked to report which numbers it used, and the handler maps those back to the
  real chunk/document metadata it already has. This avoids relying on the model to invent exact
  quotes, IDs, or page references.
- **Background ingestion:** an in-process `Channel<Guid>`-backed queue plus a `BackgroundService`
  (`IngestionBackgroundService`) runs parse → chunk → embed → ready outside the HTTP request that
  received the upload, updating `Document.Status` as it goes so the frontend can poll and show
  progress. Deliberately lighter-weight than Hangfire/Redis for this build - see
  `IIngestionQueue`'s doc comment for the swap-in story.
- **Multi-provider parsing:** `IDocumentTextExtractor` implementations are picked by file
  extension (not the client-supplied Content-Type, which is unreliable for uncommon extensions).
  `.txt`/`.md` and `.docx` (via Microsoft's `DocumentFormat.OpenXml`) are supported.

## What's not built yet

From the original plan's MVP scope — natural next slices, not started here: PDF support (the
obvious NuGet candidate, `UglyToad.PdfPig`, currently has no normal stable release on nuget.org -
its latest listed version is an oddly-named `-custom` build with placeholder metadata, which reads
as a supply-chain risk rather than something to depend on sight-unseen; worth revisiting once that
resolves, or swapping in a vetted commercial PDF library), multi-turn conversation memory (chat is
currently stateless - one question in, one grounded answer out, no persisted thread), streaming
answers over SSE, XLSX/spreadsheet ingestion, and exporting a chat thread as a shareable report.

## A note on `react-router-dom`

`npm audit` flags the installed version for a CSRF-bypass advisory that only applies to React
Router's RSC (React Server Components) mode. This app is a plain client-rendered Vite SPA using
`BrowserRouter`/`Routes` - it never enables RSC mode - so the advisory's attack surface doesn't
apply here. (An earlier, unaffected release was considered instead, but it carries its own set of
broader vulnerabilities - open redirect and XSS in ordinary `<Link>`/`useNavigate` usage - that
would apply regardless of RSC, so staying on latest was the safer call.)
