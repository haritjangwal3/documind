namespace DocuMind.Api.Contracts;

public sealed record AskQuestionRequest(Guid? DocumentId, string Question);
