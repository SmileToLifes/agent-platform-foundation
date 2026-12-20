using VectorService.Contracts.Items;

namespace VectorService.Contracts.Requests;

/// <summary>发往指定知识库及索引版本的一批向量。</summary>
public sealed class VectorUpsertRequest
{
    /// <summary>资源所属工作空间标识。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>索引所属知识库标识。</summary>
    public required Guid KnowledgeBaseId { get; init; }

    /// <summary>请求指定的索引版本。</summary>
    public required string IndexVersion { get; init; }

    /// <summary>待新增或覆盖的向量条目。</summary>
    public required IReadOnlyList<VectorUpsertItem> Items { get; init; }
}
