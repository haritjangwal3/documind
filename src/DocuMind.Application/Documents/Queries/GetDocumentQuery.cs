using DocuMind.Application.Common.Interfaces;
using DocuMind.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DocuMind.Application.Documents.Queries;

/// <summary>Used by the frontend to poll ingestion status after upload.</summary>
public sealed record GetDocumentQuery(Guid WorkspaceId, Guid DocumentId) : IRequest<DocumentDto?>;

public sealed class GetDocumentQueryHandler(IApplicationDbContext db) : IRequestHandler<GetDocumentQuery, DocumentDto?>
{
    public async Task<DocumentDto?> Handle(GetDocumentQuery request, CancellationToken cancellationToken)
    {
        return await db.Documents
            .Where(d => d.WorkspaceId == request.WorkspaceId && d.Id == request.DocumentId)
            .Select(d => new DocumentDto(d.Id, d.FileName, d.ContentType, d.Status.ToString(), d.UploadedUtc, d.ErrorMessage))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
