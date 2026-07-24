using System.Threading.Channels;
using DocuMind.Application.Common.Interfaces;

namespace DocuMind.Infrastructure.Ingestion;

/// <summary>In-process, unbounded queue backing IIngestionQueue. See the interface for why this isn't Hangfire/Redis.</summary>
public class ChannelIngestionQueue : IIngestionQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    public void QueueDocument(Guid documentId) => _channel.Writer.TryWrite(documentId);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
