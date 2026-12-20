namespace VectorService.Contracts.Responses;

/// <summary>返回逻辑索引的检索参数、活动版本及存储状态。</summary>
public sealed class VectorIndexResponse
{
    /// <summary>服务内定位逻辑索引的编码。</summary>
    public required string IndexCode { get; init; }

    /// <summary>资源所属工作空间标识。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>索引所属知识库标识。</summary>
    public required Guid KnowledgeBaseId { get; init; }

    /// <summary>单条向量必须包含的分量数。</summary>
    public required int Dimension { get; init; }

    /// <summary>索引声明的距离度量方式。</summary>
    public required string DistanceMetric { get; init; }

    /// <summary>当前用于检索的索引修订号。</summary>
    public required string ActiveRevision { get; init; }

    /// <summary>存储后端的逻辑名称。</summary>
    public required string Backend { get; init; }

    /// <summary>当前索引的可用状态。</summary>
    public required string Status { get; init; }

    /// <summary>当前索引中的向量条数。</summary>
    public required long VectorCount { get; init; }
}
