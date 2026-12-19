using System.Collections.Concurrent;
using VectorService.Contracts;

namespace AgentPlatform.VectorService.Api;

/// <summary>向量过滤条件。</summary>
public sealed class VectorFilterCriteria
{
    /// <summary>待判断的向量条目。</summary>
    public required VectorUpsertItem Item { get; init; }

    /// <summary>需要同时满足的元数据条件。</summary>
    public IReadOnlyDictionary<string, string?>? Filter { get; init; }
}
