using DocuMind.Application.Common.Interfaces;
using DocuMind.Application.Common.Models;
using DocuMind.Domain.Entities;
using FluentValidation;
using MediatR;

namespace DocuMind.Application.Documents.Commands;

public sealed record UploadDocumentCommand(
    Guid WorkspaceId,
    string FileName,
    string ContentType,
    byte[] Content) : IRequest<DocumentDto>;

public sealed class UploadDocumentCommandValidator : AbstractValidator<UploadDocumentCommand>
{
    private static readonly string[] SupportedExtensions = [".txt", ".md", ".docx"];

    public UploadDocumentCommandValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty()
            .Must(name => SupportedExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
            .WithMessage($"Only {string.Join(", ", SupportedExtensions)} files are supported.");

        RuleFor(x => x.Content).Must(c => c.Length > 0).WithMessage("File is empty.");
        RuleFor(x => x.Content).Must(c => c.Length <= 10 * 1024 * 1024).WithMessage("File exceeds the 10 MB limit.");
    }
}

public sealed class UploadDocumentCommandHandler(IApplicationDbContext db, IIngestionQueue ingestionQueue)
    : IRequestHandler<UploadDocumentCommand, DocumentDto>
{
    public async Task<DocumentDto> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = new Document(request.WorkspaceId, request.FileName, request.ContentType, request.Content);

        db.Documents.Add(document);
        await db.SaveChangesAsync(cancellationToken);

        ingestionQueue.QueueDocument(document.Id);

        return new DocumentDto(
            document.Id, document.FileName, document.ContentType,
            document.Status.ToString(), document.UploadedUtc, document.ErrorMessage);
    }
}
