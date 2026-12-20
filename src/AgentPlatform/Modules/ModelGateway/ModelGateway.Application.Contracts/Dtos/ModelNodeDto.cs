namespace ModelGateway.Application.Contracts.Dtos;

/// <summary>由已发布的执行计划提供，禁止从模型输出或用户问题推断归属。</summary>
public sealed record ModelNodeDto
{
    /// <summary>跨版本稳定的智能体标识。</summary>
    public required Guid AgentId { get; init; }

    /// <summary>执行时的智能体名称。</summary>
    public required string AgentName { get; init; }

    /// <summary>版本内的节点路径，含子流程路径，不含循环序号。</summary>
    public required string NodeId { get; init; }

    /// <summary>节点展示名称。</summary>
    public required string NodeName { get; init; }

    /// <summary>配置中心模型标识，同一模型的多个配置修订可汇总。</summary>
    public required Guid ModelId { get; init; }

    /// <summary>配置中心展示名称。</summary>
    public required string ModelName { get; init; }

    /// <summary>实际绑定的模型修订。</summary>
    public required Guid ModelRevisionId { get; init; }
}
