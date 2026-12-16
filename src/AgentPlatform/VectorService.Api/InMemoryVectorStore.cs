using System.Collections.Concurrent;
using VectorService.Contracts;

namespace AgentPlatform.VectorService.Api;

/// <summary>仅供本地联调的进程内索引，重启即丢失，不提供租户或版本隔离。</summary>
public sealed class InMemoryVectorStore : IVectorStoreAdapter
{
    /// <summary>按忽略大小写的逻辑索引编码保存索引，生命周期与当前进程一致。</summary>
    private readonly ConcurrentDictionary<string, VectorIndex> indexes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>存储后端的逻辑名称。</summary>
    public string Backend => "in-memory-bootstrap";

    /// <summary>按逻辑编码建立索引或返回同编码的已有索引。</summary>
    /// <param name="request">索引归属、维度和模型参数。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>索引的当前配置、状态和向量条数。</returns>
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

    /// <summary>按逻辑编码查找索引。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>索引描述，未找到时为空。</returns>
    public Task<VectorIndexResponse?> GetIndexAsync(
        string indexCode,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(indexes.TryGetValue(indexCode, out var index)
            ? index.ToResponse(Backend)
            : null);
    }

    /// <summary>按向量标识新增或覆盖指定索引中的分段向量。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="request">待写入的向量及目标索引版本。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>表示本批写入完成的任务。</returns>
    /// <exception cref="KeyNotFoundException">目标逻辑索引不存在。</exception>
    /// <exception cref="ArgumentException">向量维度与索引不匹配。</exception>
    /// <remarks>逐条校验并写入，后续条目失败时不会撤销已完成的写入。</remarks>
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

    /// <summary>按元数据条件和查询向量检索分段。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="request">查询向量、过滤条件和返回条数上限。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>按相关性从高到低排列的命中列表。</returns>
    /// <exception cref="KeyNotFoundException">目标逻辑索引不存在。</exception>
    /// <exception cref="ArgumentException">向量维度与索引不匹配。</exception>
    /// <remarks>联调实现固定使用余弦相似度，返回数量上限限制在 1 至 100 之间。</remarks>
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

    /// <summary>按标识删除指定逻辑索引中的向量。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="vectorIds">需要删除的向量标识集合。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>实际删除的条数，缺失或重复的标识不重复计数。</returns>
    /// <exception cref="KeyNotFoundException">目标逻辑索引不存在。</exception>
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

    /// <summary>逐项比较过滤条件和向量元数据。</summary>
    /// <param name="item">待判断的向量条目。</param>
    /// <param name="filter">需要同时满足的元数据条件。</param>
    /// <returns>无过滤条件或所有键值均匹配时为真。</returns>
    private static bool MatchesFilter(
        VectorUpsertItem item,
        IReadOnlyDictionary<string, string?>? filter)
    {
        return filter is null || filter.All(pair =>
            item.Metadata.TryGetValue(pair.Key, out var value) && value == pair.Value);
    }

    /// <summary>计算两个等长向量的余弦相似度。</summary>
    /// <param name="left">查询向量。</param>
    /// <param name="right">与查询向量维度一致的候选向量。</param>
    /// <returns>归一化点积，任一向量为零向量时返回零。</returns>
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

    /// <summary>记录内存索引的创建参数和当前向量集合。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="workspaceId">资源所属工作空间标识。</param>
    /// <param name="knowledgeBaseId">索引所属知识库标识。</param>
    /// <param name="dimension">单条向量必须包含的分量数。</param>
    /// <param name="distanceMetric">索引声明的距离度量方式。</param>
    /// <param name="embeddingModel">生成分段向量的模型名称。</param>
    /// <param name="modelVersion">生成向量时使用的模型版本。</param>
    private sealed class VectorIndex(
        string indexCode,
        Guid workspaceId,
        Guid knowledgeBaseId,
        int dimension,
        string distanceMetric,
        string embeddingModel,
        string modelVersion)
    {
        /// <summary>服务内定位逻辑索引的编码。</summary>
        public string IndexCode { get; } = indexCode;

        /// <summary>资源所属工作空间标识。</summary>
        public Guid WorkspaceId { get; } = workspaceId;

        /// <summary>索引所属知识库标识。</summary>
        public Guid KnowledgeBaseId { get; } = knowledgeBaseId;

        /// <summary>单条向量必须包含的分量数。</summary>
        public int Dimension { get; } = dimension;

        /// <summary>索引声明的距离度量方式。</summary>
        public string DistanceMetric { get; } = distanceMetric;

        /// <summary>生成分段向量的模型名称。</summary>
        public string EmbeddingModel { get; } = embeddingModel;

        /// <summary>生成向量时使用的模型版本。</summary>
        public string ModelVersion { get; } = modelVersion;

        /// <summary>按向量标识区分大小写保存的分段向量。</summary>
        public ConcurrentDictionary<string, VectorUpsertItem> Items { get; } = new(StringComparer.Ordinal);

        /// <summary>从当前索引生成联调响应。</summary>
        /// <param name="backend">生成此响应的存储后端名称。</param>
        /// <returns>使用固定修订号和当前向量条数的索引描述。</returns>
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
