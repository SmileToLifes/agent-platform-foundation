namespace VectorService.Contracts.Requests;

/// <summary>定义逻辑索引归属、向量维度和生成模型。</summary>
public sealed class CreateVectorIndexRequest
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

    /// <summary>生成分段向量的模型名称。</summary>
    public required string EmbeddingModel { get; init; }

    /// <summary>生成向量时使用的模型版本。</summary>
    public required string ModelVersion { get; init; }
}
