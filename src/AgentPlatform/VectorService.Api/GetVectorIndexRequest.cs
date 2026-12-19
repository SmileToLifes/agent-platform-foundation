using VectorService.Contracts;

namespace AgentPlatform.VectorService.Api;

/// <summary>向量索引定位条件。</summary>
public sealed class GetVectorIndexRequest
{
    /// <summary>目标逻辑索引编码。</summary>
    public required string IndexCode { get; init; }
}
