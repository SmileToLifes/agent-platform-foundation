using VectorService.Contracts.Requests;

namespace AgentPlatform.VectorService.Api.Requests;

/// <summary>索引向量写入请求。</summary>
public sealed class UpsertVectorsRequest
{
    /// <summary>目标逻辑索引编码。</summary>
    public required string IndexCode { get; init; }

    /// <summary>待写入的向量及目标索引版本。</summary>
    public required VectorUpsertRequest Request { get; init; }
}
