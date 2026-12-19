using System.Collections.Concurrent;
using VectorService.Contracts;

namespace AgentPlatform.VectorService.Api;

/// <summary>待比较向量。</summary>
public sealed class VectorPair
{
    /// <summary>查询向量。</summary>
    public required float[] Left { get; init; }

    /// <summary>与查询向量维度一致的候选向量。</summary>
    public required float[] Right { get; init; }
}
