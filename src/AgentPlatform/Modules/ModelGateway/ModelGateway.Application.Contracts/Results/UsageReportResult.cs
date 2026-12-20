using ModelGateway.Application.Contracts.Items;
using ModelGateway.Application.Contracts.Summaries;

namespace ModelGateway.Application.Contracts.Results;

/// <summary>相同筛选条件下的三个汇总视图。</summary>
public sealed class UsageReportResult
{
    /// <summary>开始日期，含当天。</summary>
    public required DateOnly From { get; init; }

    /// <summary>截止日期，含当天。</summary>
    public required DateOnly Through { get; init; }

    /// <summary>全局合计。</summary>
    public required TokenUsageSummary Summary { get; init; }

    /// <summary>按模型统计。</summary>
    public required UsageReportItem[] Models { get; init; }

    /// <summary>按智能体统计。</summary>
    public required UsageReportItem[] Agents { get; init; }

    /// <summary>按智能体、版本和节点路径统计。</summary>
    public required UsageReportItem[] Nodes { get; init; }
}
