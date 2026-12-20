using ModelGateway.Application.Contracts.Summaries;

namespace ModelGateway.Application.Contracts.Items;

/// <summary>用量分组行，标识不同的同名资源分别统计。</summary>
public sealed class UsageReportItem
{
    /// <summary>模型、智能体或节点标识。</summary>
    public required string Id { get; init; }

    /// <summary>展示名称。</summary>
    public required string Name { get; init; }

    /// <summary>用量统计。</summary>
    public required TokenUsageSummary Usage { get; init; }

    /// <summary>节点所属智能体。</summary>
    public Guid? AgentId { get; init; }

    /// <summary>节点所属智能体版本。</summary>
    public Guid? VersionId { get; init; }
}
