namespace VectorService.Contracts;

/// <summary>按向量标识批量删除指定索引中的记录。</summary>
/// <param name="VectorIds">待删除的向量标识集合。</param>
public sealed record DeleteVectorsRequest(IReadOnlyList<string> VectorIds);

/// <summary>定义逻辑索引归属、向量维度和生成模型。</summary>
/// <param name="IndexCode">服务内定位逻辑索引的编码。</param>
/// <param name="WorkspaceId">资源所属工作空间标识。</param>
/// <param name="KnowledgeBaseId">索引所属知识库标识。</param>
/// <param name="Dimension">单条向量必须包含的分量数。</param>
/// <param name="DistanceMetric">索引声明的距离度量方式。</param>
/// <param name="EmbeddingModel">生成分段向量的模型名称。</param>
/// <param name="ModelVersion">生成向量时使用的模型版本。</param>
public sealed record CreateVectorIndexRequest(
    string IndexCode,
    Guid WorkspaceId,
    Guid KnowledgeBaseId,
    int Dimension,
    string DistanceMetric,
    string EmbeddingModel,
    string ModelVersion);

/// <summary>返回逻辑索引的检索参数、活动版本及存储状态。</summary>
/// <param name="IndexCode">服务内定位逻辑索引的编码。</param>
/// <param name="WorkspaceId">资源所属工作空间标识。</param>
/// <param name="KnowledgeBaseId">索引所属知识库标识。</param>
/// <param name="Dimension">单条向量必须包含的分量数。</param>
/// <param name="DistanceMetric">索引声明的距离度量方式。</param>
/// <param name="ActiveRevision">当前用于检索的索引修订号。</param>
/// <param name="Backend">存储后端的逻辑名称。</param>
/// <param name="Status">当前索引的可用状态。</param>
/// <param name="VectorCount">当前索引中的向量条数。</param>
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

/// <summary>按稳定向量标识写入的单条分段向量及其过滤元数据。</summary>
/// <param name="VectorId">用于覆盖写入和删除的稳定向量标识。</param>
/// <param name="SegmentId">关联知识库正文分段的标识。</param>
/// <param name="Embedding">与索引维度一致的浮点向量。</param>
/// <param name="Metadata">用于匹配过滤条件的键值对。</param>
/// <param name="ContentHash">用于核对分段内容是否变化的摘要。</param>
public sealed record VectorUpsertItem(
    string VectorId,
    Guid SegmentId,
    float[] Embedding,
    IReadOnlyDictionary<string, string?> Metadata,
    string ContentHash);

/// <summary>发往指定知识库及索引版本的一批向量。</summary>
/// <param name="WorkspaceId">资源所属工作空间标识。</param>
/// <param name="KnowledgeBaseId">索引所属知识库标识。</param>
/// <param name="IndexVersion">请求指定的索引版本。</param>
/// <param name="Items">待新增或覆盖的向量条目。</param>
public sealed record VectorUpsertRequest(
    Guid WorkspaceId,
    Guid KnowledgeBaseId,
    string IndexVersion,
    IReadOnlyList<VectorUpsertItem> Items);

/// <summary>限定知识库范围、查询向量和候选数量的检索请求。</summary>
/// <param name="WorkspaceId">资源所属工作空间标识。</param>
/// <param name="KnowledgeBaseId">索引所属知识库标识。</param>
/// <param name="IndexVersion">请求指定的索引版本。</param>
/// <param name="Vector">用于相似度计算的查询向量。</param>
/// <param name="TopK">期望返回的最大命中数，内存实现限制为 1 至 100。</param>
/// <param name="Filter">要求同时匹配的元数据键值对，空值表示不附加过滤条件。</param>
public sealed record VectorQueryRequest(
    Guid WorkspaceId,
    Guid KnowledgeBaseId,
    string IndexVersion,
    float[] Vector,
    int TopK,
    IReadOnlyDictionary<string, string?>? Filter);

/// <summary>单条检索命中，调用方通过分段标识另行授权读取正文。</summary>
/// <param name="VectorId">用于覆盖写入和删除的稳定向量标识。</param>
/// <param name="SegmentId">关联知识库正文分段的标识。</param>
/// <param name="Score">命中分值，内存实现按余弦相似度降序排列。</param>
/// <param name="Metadata">用于匹配过滤条件的键值对。</param>
public sealed record VectorQueryHit(
    string VectorId,
    Guid SegmentId,
    double Score,
    IReadOnlyDictionary<string, string?> Metadata);
