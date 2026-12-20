namespace VectorService.Contracts.Items;

/// <summary>按稳定向量标识写入的单条分段向量及其过滤元数据。</summary>
public sealed class VectorUpsertItem
{
    /// <summary>用于覆盖写入和删除的稳定向量标识。</summary>
    public required string VectorId { get; init; }

    /// <summary>关联知识库正文分段的标识。</summary>
    public required Guid SegmentId { get; init; }

    /// <summary>与索引维度一致的浮点向量。</summary>
    public required float[] Embedding { get; init; }

    /// <summary>用于匹配过滤条件的键值对。</summary>
    public required IReadOnlyDictionary<string, string?> Metadata { get; init; }

    /// <summary>用于核对分段内容是否变化的摘要。</summary>
    public required string ContentHash { get; init; }
}
