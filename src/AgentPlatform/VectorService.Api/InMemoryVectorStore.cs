using System.Collections.Concurrent;
using AgentPlatform.BuildingBlocks.Vector;

namespace AgentPlatform.VectorService.Api;

public sealed class InMemoryVectorStore : IVectorStoreAdapter
{
    private readonly ConcurrentDictionary<string, VectorIndex> indexes = new(StringComparer.OrdinalIgnoreCase);

    public string Backend => "in-memory-bootstrap";

    public Task<VectorIndexResponse> CreateIndexAsync(
        CreateVectorIndexRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var index = indexes.GetOrAdd(request.IndexCode, _ => new VectorIndex(
            request.IndexCode,
            request.WorkspaceId,
            request.KnowledgeBaseId,
            request.Dimension,
            request.DistanceMetric,
            request.EmbeddingModel,
            request.ModelVersion));

        return Task.FromResult(index.ToResponse(Backend));
    }

    public Task<VectorIndexResponse?> GetIndexAsync(
        string indexCode,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(indexes.TryGetValue(indexCode, out var index)
            ? index.ToResponse(Backend)
            : null);
    }

    public Task UpsertAsync(
        string indexCode,
        VectorUpsertRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!indexes.TryGetValue(indexCode, out var index))
        {
            throw new KeyNotFoundException($"Vector index '{indexCode}' was not found.");
        }

        foreach (var item in request.Items)
        {
            if (item.Embedding.Length != index.Dimension)
            {
                throw new ArgumentException($"Vector '{item.VectorId}' dimension does not match index dimension {index.Dimension}.");
            }

            index.Items[item.VectorId] = item;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<VectorQueryHit>> QueryAsync(
        string indexCode,
        VectorQueryRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!indexes.TryGetValue(indexCode, out var index))
        {
            throw new KeyNotFoundException($"Vector index '{indexCode}' was not found.");
        }

        if (request.Vector.Length != index.Dimension)
        {
            throw new ArgumentException($"Query vector dimension does not match index dimension {index.Dimension}.");
        }

        var topK = Math.Clamp(request.TopK, 1, 100);
        var result = index.Items.Values
            .Where(item => MatchesFilter(item, request.Filter))
            .Select(item => new VectorQueryHit(
                item.VectorId,
                item.SegmentId,
                CosineSimilarity(request.Vector, item.Embedding),
                item.Metadata))
            .OrderByDescending(item => item.Score)
            .Take(topK)
            .ToArray();

        return Task.FromResult<IReadOnlyList<VectorQueryHit>>(result);
    }

    public Task<int> DeleteAsync(
        string indexCode,
        IReadOnlyList<string> vectorIds,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!indexes.TryGetValue(indexCode, out var index))
        {
            throw new KeyNotFoundException($"Vector index '{indexCode}' was not found.");
        }

        var removed = vectorIds.Count(vectorId => index.Items.TryRemove(vectorId, out _));
        return Task.FromResult(removed);
    }

    private static bool MatchesFilter(
        VectorUpsertItem item,
        IReadOnlyDictionary<string, string?>? filter)
    {
        return filter is null || filter.All(pair =>
            item.Metadata.TryGetValue(pair.Key, out var value) && value == pair.Value);
    }

    private static double CosineSimilarity(float[] left, float[] right)
    {
        double dot = 0;
        double leftNorm = 0;
        double rightNorm = 0;

        for (var index = 0; index < left.Length; index++)
        {
            dot += left[index] * right[index];
            leftNorm += left[index] * left[index];
            rightNorm += right[index] * right[index];
        }

        return leftNorm == 0 || rightNorm == 0
            ? 0
            : dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm));
    }

    private sealed class VectorIndex(
        string indexCode,
        Guid workspaceId,
        Guid knowledgeBaseId,
        int dimension,
        string distanceMetric,
        string embeddingModel,
        string modelVersion)
    {
        public string IndexCode { get; } = indexCode;
        public Guid WorkspaceId { get; } = workspaceId;
        public Guid KnowledgeBaseId { get; } = knowledgeBaseId;
        public int Dimension { get; } = dimension;
        public string DistanceMetric { get; } = distanceMetric;
        public string EmbeddingModel { get; } = embeddingModel;
        public string ModelVersion { get; } = modelVersion;
        public ConcurrentDictionary<string, VectorUpsertItem> Items { get; } = new(StringComparer.Ordinal);

        public VectorIndexResponse ToResponse(string backend) => new(
            IndexCode,
            WorkspaceId,
            KnowledgeBaseId,
            Dimension,
            DistanceMetric,
            "bootstrap",
            backend,
            "ready",
            Items.Count);
    }
}
