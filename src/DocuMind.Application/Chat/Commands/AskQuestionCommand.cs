using DocuMind.Application.Common.Interfaces;
using DocuMind.Application.Common.Models;
using DocuMind.Domain.Enums;
using DocuMind.Domain.Services;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DocuMind.Application.Chat.Commands;

public sealed record AskQuestionCommand(Guid WorkspaceId, Guid? DocumentId, string Question) : IRequest<ChatAnswerDto>;

public sealed class AskQuestionCommandValidator : AbstractValidator<AskQuestionCommand>
{
    public AskQuestionCommandValidator()
    {
        RuleFor(x => x.Question).NotEmpty().MaximumLength(2000);
    }
}

public sealed class AskQuestionCommandHandler(
    IApplicationDbContext db,
    IEmbeddingService embeddingService,
    IChatCompletionService chatCompletionService) : IRequestHandler<AskQuestionCommand, ChatAnswerDto>
{
    private const int TopK = 4;

    public async Task<ChatAnswerDto> Handle(AskQuestionCommand request, CancellationToken cancellationToken)
    {
        var candidates = await db.Chunks
            .Where(c => c.Document.WorkspaceId == request.WorkspaceId)
            .Where(c => c.Document.Status == DocumentStatus.Ready)
            .Where(c => request.DocumentId == null || c.DocumentId == request.DocumentId)
            .Select(c => new
            {
                c.Id,
                c.DocumentId,
                DocumentName = c.Document.FileName,
                c.ChunkIndex,
                c.Content,
                c.Embedding,
            })
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return new ChatAnswerDto(
                "There are no ready documents to answer from yet. Upload a document and wait for it to finish processing.",
                []);
        }

        var questionEmbedding = await embeddingService.EmbedAsync(request.Question, cancellationToken);

        var topMatches = VectorSimilarity.TopK(questionEmbedding, candidates, TopK, c => c.Embedding);

        // Number sources 1..N so the model can cite by number instead of inventing an ID or quote.
        var numberedContext = topMatches
            .Select((match, index) => (Number: index + 1, Match: match))
            .ToList();

        var context = numberedContext
            .Select(x => new RetrievedChunkContext(x.Number, x.Match.DocumentName, x.Match.Content))
            .ToList();

        var result = await chatCompletionService.AskAsync(request.Question, context, cancellationToken);

        var citations = numberedContext
            .Where(x => result.CitedSourceNumbers.Contains(x.Number))
            .Select(x => new CitationDto(x.Match.DocumentId, x.Match.DocumentName, x.Match.ChunkIndex, x.Match.Content))
            .ToList();

        return new ChatAnswerDto(result.Answer, citations);
    }
}
