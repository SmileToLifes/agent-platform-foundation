namespace ModelGateway.Application.Contracts.Requests;

/// <summary>用量报表筛选条件。</summary>
public sealed class UsageReportRequest
{
    /// <summary>UTC 起始日期。</summary>
    public DateOnly? From { get; init; }

    /// <summary>UTC 截止日期。</summary>
    public DateOnly? Through { get; init; }

    /// <summary>可选模型筛选。</summary>
    public Guid? ModelId { get; init; }

    /// <summary>可选智能体筛选。</summary>
    public Guid? AgentId { get; init; }
}
