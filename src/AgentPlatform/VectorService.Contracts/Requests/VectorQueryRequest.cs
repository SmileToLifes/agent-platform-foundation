namespace VectorService.Contracts.Requests;

/// <summary>限定知识库范围、查询向量和候选数量的检索请求。</summary>
public sealed class VectorQueryRequest
{
    /// <summary>资源所属工作空间标识。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>索引所属知识库标识。</summary>
    public required Guid KnowledgeBaseId { get; init; }

    /// <summary>请求指定的索引版本。</summary>
    public required string IndexVersion { get; init; }

    /// <summary>用于相似度计算的查询向量。</summary>
    public required float[] Vector { get; init; }

    /// <summary>期望返回的最大命中数，内存实现限制为 1 至 100。</summary>
    public required int TopK { get; init; }

    /// <summary>要求同时匹配的元数据键值对，空值表示不附加过滤条件。</summary>
    public IReadOnlyDictionary<string, string?>? Filter { get; init; }
}
