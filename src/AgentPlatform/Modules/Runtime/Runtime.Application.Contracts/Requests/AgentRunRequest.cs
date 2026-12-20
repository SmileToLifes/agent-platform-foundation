using ModelGateway.Application.Contracts.Dtos;
using Tools.Application.Contracts.Policies;
using Tools.Application.Contracts.Scopes;

namespace Runtime.Application.Contracts.Requests;

/// <summary>智能体执行参数。</summary>
public sealed class AgentRunRequest
{
    /// <summary>宿主已验证的执行身份。</summary>
    public required ExecutionScope Scope { get; init; }

    /// <summary>当前模型节点的稳定身份及配置修订。</summary>
    public required ModelNodeDto Node { get; init; }

    /// <summary>版本冻结的工具策略。</summary>
    public required ToolExecutionPolicy Policy { get; init; }

    /// <summary>版本冻结的智能体描述。</summary>
    public required string Description { get; init; }

    /// <summary>用户提问。</summary>
    public required string Question { get; init; }

    /// <summary>最大调用次数，额外保留一次生成回答的机会。</summary>
    public int MaxCalls { get; init; } = 4;
}
