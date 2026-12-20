namespace Agents.Application.Contracts.Dtos;

/// <summary>智能体列表项，仅返回标识、编码、名称和状态。</summary>
public sealed class AgentDto
{
    /// <summary>智能体唯一标识。</summary>
    public required Guid Id { get; init; }

    /// <summary>工作空间内未删除智能体的唯一编码。</summary>
    public required string Code { get; init; }

    /// <summary>智能体显示名称。</summary>
    public required string Name { get; init; }

    /// <summary>智能体当前业务状态。</summary>
    public required string Status { get; init; }
}
