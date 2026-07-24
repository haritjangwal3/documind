namespace DocuMind.Domain.Enums;

public enum DocumentStatus
{
    Queued = 0,
    Parsing = 1,
    Embedding = 2,
    Ready = 3,
    Failed = 4,
}
