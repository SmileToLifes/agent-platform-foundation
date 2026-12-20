namespace VectorService.Contracts.Items;

/// <summary>单条检索命中，调用方通过分段标识另行授权读取正文。</summary>
public sealed class VectorQueryHit
{
    /// <summary>用于覆盖写入和删除的稳定向量标识。</summary>
    public required string VectorId { get; init; }

    /// <summary>关联知识库正文分段的标识。</summary>
    public required Guid SegmentId { get; init; }

    /// <summary>命中分值，内存实现按余弦相似度降序排列。</summary>
    public required double Score { get; init; }

    /// <summary>用于匹配过滤条件的键值对。</summary>
    public required IReadOnlyDictionary<string, string?> Metadata { get; init; }
}
