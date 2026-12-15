namespace AgentPlatform.BuildingBlocks.Vector;

public sealed record CreateVectorIndexRequest(
    string IndexCode,
    Guid WorkspaceId,
    Guid KnowledgeBaseId,
    int Dimension,
    string DistanceMetric,
    string EmbeddingModel,
    string ModelVersion);

public sealed record VectorIndexResponse(
    string IndexCode,
    Guid WorkspaceId,
    Guid KnowledgeBaseId,
    int Dimension,
    string DistanceMetric,
    string ActiveRevision,
    string Backend,
    string Status,
    long VectorCount);

public sealed record VectorUpsertItem(
    string VectorId,
    Guid SegmentId,
    float[] Embedding,
    IReadOnlyDictionary<string, string?> Metadata,
    string ContentHash);

public sealed record VectorUpsertRequest(
    Guid WorkspaceId,
    Guid KnowledgeBaseId,
    string IndexVersion,
    IReadOnlyList<VectorUpsertItem> Items);

public sealed record VectorQueryRequest(
    Guid WorkspaceId,
    Guid KnowledgeBaseId,
    string IndexVersion,
    float[] Vector,
    int TopK,
    IReadOnlyDictionary<string, string?>? Filter);

public sealed record VectorQueryHit(
    string VectorId,
    Guid SegmentId,
    double Score,
    IReadOnlyDictionary<string, string?> Metadata);

public interface IVectorStoreAdapter
{
    string Backend { get; }

    Task<VectorIndexResponse> CreateIndexAsync(
        CreateVectorIndexRequest request,
        CancellationToken cancellationToken);

    Task<VectorIndexResponse?> GetIndexAsync(
        string indexCode,
        CancellationToken cancellationToken);

    Task UpsertAsync(
        string indexCode,
        VectorUpsertRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<VectorQueryHit>> QueryAsync(
        string indexCode,
        VectorQueryRequest request,
        CancellationToken cancellationToken);

    Task<int> DeleteAsync(
        string indexCode,
        IReadOnlyList<string> vectorIds,
        CancellationToken cancellationToken);
}
