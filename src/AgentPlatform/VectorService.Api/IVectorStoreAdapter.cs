using VectorService.Contracts;

namespace AgentPlatform.VectorService.Api;

/// <summary>向量服务内部使用的存储适配契约，隔离具体索引引擎。</summary>
public interface IVectorStoreAdapter
{
    /// <summary>存储后端的逻辑名称。</summary>
    string Backend { get; }

    /// <summary>按逻辑编码建立索引或返回同编码的已有索引。</summary>
    /// <param name="request">索引归属、维度和模型参数。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>索引的当前配置、状态和向量条数。</returns>
    Task<VectorIndexResponse> CreateIndexAsync(
        CreateVectorIndexRequest request,
        CancellationToken cancellationToken);

    /// <summary>按逻辑编码查找索引。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>索引描述，未找到时为空。</returns>
    Task<VectorIndexResponse?> GetIndexAsync(
        string indexCode,
        CancellationToken cancellationToken);

    /// <summary>按向量标识新增或覆盖指定索引中的分段向量。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="request">待写入的向量及目标索引版本。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>表示本批写入完成的任务。</returns>
    Task UpsertAsync(
        string indexCode,
        VectorUpsertRequest request,
        CancellationToken cancellationToken);

    /// <summary>按元数据条件和查询向量检索分段。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="request">查询向量、过滤条件和返回条数上限。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>按相关性从高到低排列的命中列表。</returns>
    Task<IReadOnlyList<VectorQueryHit>> QueryAsync(
        string indexCode,
        VectorQueryRequest request,
        CancellationToken cancellationToken);

    /// <summary>按标识删除指定逻辑索引中的向量。</summary>
    /// <param name="indexCode">目标逻辑索引编码。</param>
    /// <param name="vectorIds">需要删除的向量标识集合。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>实际删除的条数，缺失或重复的标识不重复计数。</returns>
    Task<int> DeleteAsync(
        string indexCode,
        IReadOnlyList<string> vectorIds,
        CancellationToken cancellationToken);
}
