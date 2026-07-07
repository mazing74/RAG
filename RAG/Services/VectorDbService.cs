using ChatWithFilesRAG.Models;
using Microsoft.SemanticKernel;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace ChatWithFilesRAG.Services;

public class VectorDbService
{
    private readonly QdrantClient _client;
    private readonly QdrantOptions _options;
    private readonly SemaphoreSlim _collectionLock = new(1, 1);
    private bool _collectionReady;

    public VectorDbService(QdrantClient client, QdrantOptions options)
    {
        _client = client;
        _options = options;
    }

    public VectorDbService(QdrantClient client, Microsoft.Extensions.Options.IOptions<QdrantOptions> options)
        : this(client, options.Value)
    {
    }

    [KernelFunction]
    public async Task EnsureCollectionAsync(CancellationToken cancellationToken = default)
    {
        if (_collectionReady)
        {
            return;
        }

        await _collectionLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_collectionReady)
            {
                return;
            }

            try
            {
                await _client.GetCollectionInfoAsync(_options.CollectionName, cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await _client.CreateCollectionAsync(
                    _options.CollectionName,
                    new VectorParams { Size = (ulong)_options.VectorSize, Distance = Distance.Cosine },
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            _collectionReady = true;
        }
        finally
        {
            _collectionLock.Release();
        }
    }

    [KernelFunction]
    public async Task UpsertChunksAsync(IEnumerable<ChunkRecord> chunks, CancellationToken cancellationToken = default)
    {
        await EnsureCollectionAsync(cancellationToken).ConfigureAwait(false);

        var points = new List<PointStruct>();
        foreach (var chunk in chunks)
        {
            points.Add(new PointStruct
            {
                Id = new PointId { Uuid = Guid.NewGuid().ToString() },
                Vectors = chunk.Vector,
                Payload =
                {
                    ["text"] = new Qdrant.Client.Grpc.Value { StringValue = chunk.Text }
                }
            });
        }

        if (points.Count == 0)
        {
            return;
        }

        await _client.UpsertAsync(_options.CollectionName, points, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    [KernelFunction]
    public async Task<IReadOnlyList<string>> SearchAsync(float[] embedding, int limit, CancellationToken cancellationToken = default)
    {
        await EnsureCollectionAsync(cancellationToken).ConfigureAwait(false);

        var results = await _client.SearchAsync(
            _options.CollectionName,
            embedding,
            limit: (ulong)limit,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var chunks = new List<string>();
        foreach (var result in results)
        {
            if (result.Payload.TryGetValue("text", out var value) && !string.IsNullOrWhiteSpace(value.StringValue))
            {
                chunks.Add(value.StringValue);
            }
        }

        return chunks;
    }
}
