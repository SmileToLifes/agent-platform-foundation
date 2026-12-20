using VectorService.Contracts.Requests;

namespace AgentPlatform.VectorService.Api.Requests;

/// <summary>索引向量检索请求。</summary>
public sealed class SearchVectorsRequest
{
    /// <summary>目标逻辑索引编码。</summary>
    public required string IndexCode { get; init; }

    /// <summary>查询向量、过滤条件和返回条数上限。</summary>
    public required VectorQueryRequest Request { get; init; }
}
