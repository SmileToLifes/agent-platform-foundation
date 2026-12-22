using AgentPlatform.VectorService.Api.Criteria;
using AgentPlatform.VectorService.Api.Requests;
using AgentPlatform.VectorService.Api.Values;
using VectorService.Contracts.Items;
using VectorService.Contracts.Requests;
using VectorService.Contracts.Responses;
using System.Collections.Concurrent;

namespace AgentPlatform.VectorService.Api.Adapters;

/// <summary>仅供本地联调的进程内索引，重启即丢失，不提供租户或版本隔离。</summary>
public sealed class InMemoryVectorStore : IVectorStoreAdapter
{
    /// <summary>按忽略大小写的逻辑索引编码保存索引，生命周期与当前进程一致。</summary>
    private readonly ConcurrentDictionary<string, VectorIndex> _indexes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>存储后端的逻辑名称。</summary>
    private const string StoreName = "in-memory-bootstrap";

    /// <summary>当前进程内向量存储的后端标识。</summary>
    public string Backend => StoreName;

    /// <summary>按逻辑编码建立索引或返回同编码的已有索引。</summary>
    /// <param name="request">索引归属、维度和模型参数。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>索引的当前配置、状态和向量条数。</returns>
    public Task<VectorIndexResponse> CreateIndexAsync(
        CreateVectorIndexRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var index = _indexes.GetOrAdd(request.IndexCode, _ => new VectorIndex(request));

        return Task.FromResult(index.ToResponse());
    }

    /// <summary>按逻辑编码查找索引。</summary>
    /// <param name="request">向量索引定位条件。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>索引描述，未找到时为空。</returns>
    public Task<VectorIndexResponse?> GetIndexAsync(GetVectorIndexRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_indexes.TryGetValue(request.IndexCode, out var index)
            ? index.ToResponse()
            : null);
    }

    /// <summary>按向量标识新增或覆盖指定索引中的分段向量。</summary>
    /// <param name="inputRequest">索引向量写入请求。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>表示本批写入完成的任务。</returns>
    /// <exception cref="KeyNotFoundException">目标逻辑索引不存在。</exception>
    /// <exception cref="ArgumentException">向量维度与索引不匹配。</exception>
    /// <remarks>逐条校验并写入，后续条目失败时不会撤销已完成的写入。</remarks>
    public Task UpsertAsync(UpsertVectorsRequest inputRequest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_indexes.TryGetValue(inputRequest.IndexCode, out var index))
        {
            throw new KeyNotFoundException($"Vector index '{inputRequest.IndexCode}' was not found.");
        }

        foreach (var item in inputRequest.Request.Items)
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
    /// <param name="inputRequest">索引向量检索请求。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>按相关性从高到低排列的命中列表。</returns>
    /// <exception cref="KeyNotFoundException">目标逻辑索引不存在。</exception>
    /// <exception cref="ArgumentException">向量维度与索引不匹配。</exception>
    /// <remarks>联调实现固定使用余弦相似度，返回数量上限限制在 1 至 100 之间。</remarks>
    public Task<IReadOnlyList<VectorQueryHit>> QueryAsync(SearchVectorsRequest inputRequest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_indexes.TryGetValue(inputRequest.IndexCode, out var index))
        {
            throw new KeyNotFoundException($"Vector index '{inputRequest.IndexCode}' was not found.");
        }

        if (inputRequest.Request.Vector.Length != index.Dimension)
        {
            throw new ArgumentException($"Query vector dimension does not match index dimension {index.Dimension}.");
        }

        var topK = Math.Clamp(inputRequest.Request.TopK, 1, 100);
        var result = index.Items.Values
            .Where(item => MatchesFilter(new VectorFilterCriteria { Item = item, Filter = inputRequest.Request.Filter }))
            .Select(item => new VectorQueryHit
            {
                VectorId = item.VectorId,
                SegmentId = item.SegmentId,
                Score = CosineSimilarity(new VectorPair { Left = inputRequest.Request.Vector, Right = item.Embedding }),
                Metadata = item.Metadata
            })
            .OrderByDescending(item => item.Score)
            .Take(topK)
            .ToArray();

        return Task.FromResult<IReadOnlyList<VectorQueryHit>>(result);
    }

    /// <summary>按标识删除指定逻辑索引中的向量。</summary>
    /// <param name="request">索引向量删除请求。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>实际删除的条数，缺失或重复的标识不重复计数。</returns>
    /// <exception cref="KeyNotFoundException">目标逻辑索引不存在。</exception>
    public Task<int> DeleteAsync(RemoveVectorsRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_indexes.TryGetValue(request.IndexCode, out var index))
        {
            throw new KeyNotFoundException($"Vector index '{request.IndexCode}' was not found.");
        }

        var removed = request.VectorIds.Count(vectorId => index.Items.TryRemove(vectorId, out _));
        return Task.FromResult(removed);
    }

    /// <summary>逐项比较过滤条件和向量元数据。</summary>
    /// <param name="request">向量过滤条件。</param>
    /// <returns>无过滤条件或所有键值均匹配时为真。</returns>
    private static bool MatchesFilter(VectorFilterCriteria request)
    {
        return request.Filter is null || request.Filter.All(pair =>
            request.Item.Metadata.TryGetValue(pair.Key, out var value) && value == pair.Value);
    }

    /// <summary>计算两个等长向量的余弦相似度。</summary>
    /// <param name="request">待比较向量。</param>
    /// <returns>归一化点积，任一向量为零向量时返回零。</returns>
    private static double CosineSimilarity(VectorPair request)
    {
        double dot = 0;
        double leftNorm = 0;
        double rightNorm = 0;

        for (var index = 0; index < request.Left.Length; index++)
        {
            dot += request.Left[index] * request.Right[index];
            leftNorm += request.Left[index] * request.Left[index];
            rightNorm += request.Right[index] * request.Right[index];
        }

        return leftNorm == 0 || rightNorm == 0
            ? 0
            : dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm));
    }

    /// <summary>记录内存索引的创建参数和当前向量集合。</summary>
    private sealed class VectorIndex
    {
        /// <summary>索引的不可变创建参数。</summary>
        private readonly CreateVectorIndexRequest _settings;

        /// <summary>保存初始索引配置。</summary>
        /// <param name="settings">索引配置。</param>
        public VectorIndex(CreateVectorIndexRequest settings) => _settings = settings;

        /// <summary>索引维度。</summary>
        public int Dimension => _settings.Dimension;

        /// <summary>按向量标识区分大小写保存的分段向量。</summary>
        public ConcurrentDictionary<string, VectorUpsertItem> Items { get; } = new(StringComparer.Ordinal);

        /// <summary>从当前索引生成联调响应。</summary>
        /// <returns>使用固定修订号和当前向量条数的索引描述。</returns>
        public VectorIndexResponse ToResponse() => new VectorIndexResponse
        {
            IndexCode = _settings.IndexCode,
            WorkspaceId = _settings.WorkspaceId,
            KnowledgeBaseId = _settings.KnowledgeBaseId,
            Dimension = _settings.Dimension,
            DistanceMetric = _settings.DistanceMetric,
            ActiveRevision = "bootstrap",
            Backend = StoreName,
            Status = "ready",
            VectorCount = Items.Count
        };
    }
}
