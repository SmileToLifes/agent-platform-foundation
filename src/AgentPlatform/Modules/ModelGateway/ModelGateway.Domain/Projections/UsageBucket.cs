namespace ModelGateway.Domain.Projections;

/// <summary>数据库按来源聚合的行，应用层据此合并不同展示维度。</summary>
public sealed class UsageBucket
{
    /// <summary>模型标识。</summary>
    public required Guid Model { get; init; }

    /// <summary>模型名称。</summary>
    public required string ModelName { get; init; }

    /// <summary>智能体标识。</summary>
    public required Guid Agent { get; init; }

    /// <summary>智能体名称。</summary>
    public required string AgentName { get; init; }

    /// <summary>智能体版本。</summary>
    public required Guid Version { get; init; }

    /// <summary>节点路径。</summary>
    public required string Node { get; init; }

    /// <summary>节点名称。</summary>
    public required string NodeName { get; init; }

    /// <summary>组内最近请求时间。</summary>
    public required DateTimeOffset Last { get; init; }

    /// <summary>请求次数。</summary>
    public required long Calls { get; init; }

    /// <summary>失败次数。</summary>
    public required long Failures { get; init; }

    /// <summary>已知输入合计。</summary>
    public long? Input { get; init; }

    /// <summary>已知输出合计。</summary>
    public long? Output { get; init; }

    /// <summary>已知总量合计。</summary>
    public long? Total { get; init; }

    /// <summary>总量缺失次数。</summary>
    public required long Missing { get; init; }
}
