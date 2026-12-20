using VectorService.Contracts.Items;
using System.Collections.Concurrent;

namespace AgentPlatform.VectorService.Api.Criteria;

/// <summary>向量过滤条件。</summary>
public sealed class VectorFilterCriteria
{
    /// <summary>待判断的向量条目。</summary>
    public required VectorUpsertItem Item { get; init; }

    /// <summary>需要同时满足的元数据条件。</summary>
    public IReadOnlyDictionary<string, string?>? Filter { get; init; }
}
