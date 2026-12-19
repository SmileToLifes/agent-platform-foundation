using VectorService.Contracts;

namespace AgentPlatform.VectorService.Api;

/// <summary>索引向量删除请求。</summary>
public sealed class RemoveVectorsRequest
{
    /// <summary>目标逻辑索引编码。</summary>
    public required string IndexCode { get; init; }

    /// <summary>需要删除的向量标识集合。</summary>
    public required IReadOnlyList<string> VectorIds { get; init; }
}
