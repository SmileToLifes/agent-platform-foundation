namespace ModelGateway.Domain.Entities;

/// <summary>不可变模型计量记录，每次网关请求一条。</summary>
public sealed record ModelCall
{
    /// <summary>隔离键。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>工作空间内的唯一调用 ID。</summary>
    public required Guid CallId { get; init; }

    /// <summary>关联智能体执行。</summary>
    public required Guid ExecutionId { get; init; }

    /// <summary>智能体标识。</summary>
    public required Guid AgentId { get; init; }

    /// <summary>智能体名称快照。</summary>
    public required string AgentName { get; init; }

    /// <summary>智能体版本。</summary>
    public required Guid VersionId { get; init; }

    /// <summary>版本内稳定节点路径。</summary>
    public required string NodeId { get; init; }

    /// <summary>节点名称快照。</summary>
    public required string NodeName { get; init; }

    /// <summary>模型配置标识。</summary>
    public required Guid ModelId { get; init; }

    /// <summary>模型展示名称。</summary>
    public required string ModelName { get; init; }

    /// <summary>模型修订标识。</summary>
    public required Guid ModelRevisionId { get; init; }

    /// <summary>UTC 请求时间。</summary>
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>本次模型决策是否成功。</summary>
    public required bool Success { get; init; }

    /// <summary>已知输入量。</summary>
    public long? InputTokens { get; init; }

    /// <summary>已知输出量。</summary>
    public long? OutputTokens { get; init; }

    /// <summary>供应商总量或由完整输入、输出推导的总量。</summary>
    public long? TotalTokens { get; init; }
}
