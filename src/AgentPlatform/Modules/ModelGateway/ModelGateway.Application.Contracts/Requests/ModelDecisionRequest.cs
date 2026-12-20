using ModelGateway.Application.Contracts.Contexts;
using ModelGateway.Application.Contracts.Dtos;

namespace ModelGateway.Application.Contracts.Requests;

/// <summary>单轮模型决策输入。</summary>
public sealed class ModelDecisionRequest
{
    /// <summary>本次模型请求的用量归属。</summary>
    public required ModelInvocationContext Invocation { get; init; }

    /// <summary>固定版本的系统指令。</summary>
    public required string Description { get; init; }

    /// <summary>用户输入。</summary>
    public required string Question { get; init; }

    /// <summary>本轮获准声明的工具。</summary>
    public required IReadOnlyList<ModelToolDto> Tools { get; init; }

    /// <summary>当前执行中已完成的工具交互。</summary>
    public required IReadOnlyList<ToolExchangeDto> History { get; init; }
}
