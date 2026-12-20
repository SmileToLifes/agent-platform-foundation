using Tools.Application.Contracts.Enums;
using System.Collections.Immutable;

namespace Tools.Application.Contracts.Policies;

/// <summary>由已发布智能体版本提供的不可变策略。</summary>
public sealed record ToolExecutionPolicy
{
    /// <summary>候选选择模式。</summary>
    public required ToolMode Mode { get; init; }

    /// <summary>本地调用名与固定修订号的映射。</summary>
    public required ImmutableDictionary<string, string> Fixed { get; init; }

    /// <summary>发布时冻结的 tool_category 项编码列表。</summary>
    public required ImmutableArray<string> Categories { get; init; }

    /// <summary>固定和动态候选合计上限。</summary>
    public int Limit { get; init; } = 10;
}
