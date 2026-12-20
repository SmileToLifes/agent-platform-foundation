using AgentPlatform.VectorService.Api.Requests;
using VectorService.Contracts.Items;
using VectorService.Contracts.Requests;
using VectorService.Contracts.Responses;

namespace AgentPlatform.VectorService.Api.Adapters;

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
    /// <param name="request">向量索引定位条件。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>索引描述，未找到时为空。</returns>
    Task<VectorIndexResponse?> GetIndexAsync(GetVectorIndexRequest request, CancellationToken cancellationToken);

    /// <summary>按向量标识新增或覆盖指定索引中的分段向量。</summary>
    /// <param name="inputRequest">索引向量写入请求。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>表示本批写入完成的任务。</returns>
    Task UpsertAsync(UpsertVectorsRequest inputRequest, CancellationToken cancellationToken);

    /// <summary>按元数据条件和查询向量检索分段。</summary>
    /// <param name="inputRequest">索引向量检索请求。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>按相关性从高到低排列的命中列表。</returns>
    Task<IReadOnlyList<VectorQueryHit>> QueryAsync(SearchVectorsRequest inputRequest, CancellationToken cancellationToken);

    /// <summary>按标识删除指定逻辑索引中的向量。</summary>
    /// <param name="request">索引向量删除请求。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>实际删除的条数，缺失或重复的标识不重复计数。</returns>
    Task<int> DeleteAsync(RemoveVectorsRequest request, CancellationToken cancellationToken);
}
