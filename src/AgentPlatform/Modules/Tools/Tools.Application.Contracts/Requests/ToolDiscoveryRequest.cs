using Tools.Application.Contracts.Policies;
using Tools.Application.Contracts.Scopes;

namespace Tools.Application.Contracts.Requests;

/// <summary>工具发现条件。</summary>
public sealed class ToolDiscoveryRequest
{
    /// <summary>可信执行身份。</summary>
    public required ExecutionScope Scope { get; init; }

    /// <summary>当前版本策略。</summary>
    public required ToolExecutionPolicy Policy { get; init; }

    /// <summary>已发布的智能体职责。</summary>
    public required string Description { get; init; }

    /// <summary>用户问题，仅参与排序。</summary>
    public required string Question { get; init; }
}
