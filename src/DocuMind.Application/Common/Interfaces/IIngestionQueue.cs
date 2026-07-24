namespace DocuMind.Application.Common.Interfaces;

/// <summary>
/// A queue of documents awaiting background ingestion (parse -> chunk -> embed). Infrastructure
/// implements this with an in-process channel and a hosted background worker - deliberately
/// lighter-weight than Hangfire/Redis for this portfolio build; swapping in a real job queue
/// later only means replacing the Infrastructure implementation.
/// </summary>
public interface IIngestionQueue
{
    void QueueDocument(Guid documentId);

    IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken);
}
