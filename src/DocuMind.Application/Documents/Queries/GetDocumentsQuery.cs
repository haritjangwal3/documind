using DocuMind.Application.Common.Interfaces;
using DocuMind.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DocuMind.Application.Documents.Queries;

public sealed record GetDocumentsQuery(Guid WorkspaceId) : IRequest<List<DocumentDto>>;

public sealed class GetDocumentsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetDocumentsQuery, List<DocumentDto>>
{
    public async Task<List<DocumentDto>> Handle(GetDocumentsQuery request, CancellationToken cancellationToken)
    {
        return await db.Documents
            .Where(d => d.WorkspaceId == request.WorkspaceId)
            .OrderByDescending(d => d.UploadedUtc)
            .Select(d => new DocumentDto(d.Id, d.FileName, d.ContentType, d.Status.ToString(), d.UploadedUtc, d.ErrorMessage))
            .ToListAsync(cancellationToken);
    }
}
