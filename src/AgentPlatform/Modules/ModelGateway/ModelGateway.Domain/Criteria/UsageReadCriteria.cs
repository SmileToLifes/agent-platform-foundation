namespace ModelGateway.Domain.Criteria;

/// <summary>用量事实查询范围。</summary>
public sealed class UsageReadCriteria
{
    /// <summary>已授权工作空间。</summary>
    public required Guid Workspace { get; init; }

    /// <summary>包含的 UTC 起点。</summary>
    public required DateTimeOffset Start { get; init; }

    /// <summary>排除的 UTC 终点。</summary>
    public required DateTimeOffset End { get; init; }

    /// <summary>可选模型。</summary>
    public Guid? Model { get; init; }

    /// <summary>可选智能体。</summary>
    public Guid? Agent { get; init; }
}
