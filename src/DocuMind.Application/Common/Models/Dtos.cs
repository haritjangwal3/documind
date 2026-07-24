namespace DocuMind.Application.Common.Models;

public sealed record DocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    string Status,
    DateTime UploadedUtc,
    string? ErrorMessage);

public sealed record CitationDto(Guid DocumentId, string DocumentName, int ChunkIndex, string Quote);

public sealed record ChatAnswerDto(string Answer, IReadOnlyList<CitationDto> Citations);
