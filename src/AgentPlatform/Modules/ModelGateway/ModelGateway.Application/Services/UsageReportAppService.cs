using ModelGateway.Application.Contracts.Access;
using ModelGateway.Application.Contracts.IServices;
using ModelGateway.Application.Contracts.Items;
using ModelGateway.Application.Contracts.Requests;
using ModelGateway.Application.Contracts.Results;
using ModelGateway.Application.Contracts.Summaries;
using ModelGateway.Domain.Criteria;
using ModelGateway.Domain.IRepositories;
using ModelGateway.Domain.Projections;

namespace ModelGateway.Application.Services;

/// <summary>在同一批数据库分组结果上构建三个可对账的统计视图。</summary>
public sealed class UsageReportAppService : IUsageReportAppService
{
    /// <summary>当前请求的统计权限。</summary>
    private readonly IUsageAccess _access;
    /// <summary>用量仓储。</summary>
    private readonly IModelCallRepository _store;

    /// <summary>初始化 UsageReportAppService。</summary>
    /// <param name="access">当前请求的统计权限。</param>
    /// <param name="store">用量仓储。</param>
    public UsageReportAppService(IUsageAccess access, IModelCallRepository store)
    {
        _access = access;
        _store = store;
    }

    /// <summary>按工作空间和日期汇总模型、智能体与节点用量。</summary>
    /// <param name="request">日期范围和可选的模型、智能体筛选条件。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>用量汇总，缺少查看权限时为空。</returns>
    public async Task<UsageReportResult?> QueryAsync(UsageReportRequest request, CancellationToken cancellationToken)
    {
        if (_access.WorkspaceId is not Guid workspace || workspace == Guid.Empty) return null;
        var last = request.Through ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var first = request.From ?? DateOnly.FromDayNumber(Math.Max(0, last.DayNumber - 29));
        if (last < first || last.DayNumber - first.DayNumber >= 366 || last == DateOnly.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(request.Through));

        var rows = await _store.ReadAsync(new UsageReadCriteria
        {
            Workspace = workspace,
            Start = first.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            End = last.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            Model = request.ModelId,
            Agent = request.AgentId
        }, cancellationToken);
        // 名称变更按稳定 ID 汇总，展示筛选区间内最近一次使用的名称。
        var ordered = rows.OrderByDescending(r => r.Last).ToArray();
        return new UsageReportResult
        {
            From = first,
            Through = last,
            Summary = Sum(new UsageGroup { Rows = ordered }),
            Models = ordered.GroupBy(r => r.Model).Select(g => new UsageReportItem { Id = g.Key.ToString(), Name = g.First().ModelName, Usage = Sum(new UsageGroup { Rows = g }) })
                .OrderByDescending(r => r.Usage.Total).ToArray(),
            Agents = ordered.GroupBy(r => r.Agent).Select(g => new UsageReportItem { Id = g.Key.ToString(), Name = g.First().AgentName, Usage = Sum(new UsageGroup { Rows = g }) })
                .OrderByDescending(r => r.Usage.Total).ToArray(),
            Nodes = ordered.GroupBy(r => (r.Agent, r.Version, r.Node))
                .Select(g => new UsageReportItem
                {
                    Id = g.Key.Node,
                    Name = g.First().NodeName,
                    Usage = Sum(new UsageGroup { Rows = g }),
                    AgentId = g.Key.Agent,
                    VersionId = g.Key.Version
                })
                .OrderByDescending(r => r.Usage.Total).ToArray()
        };
    }

    /// <summary>按统计维度分组的计量行。</summary>
    private sealed class UsageGroup
    {
        /// <summary>本组的来源记录。</summary>
        public required IEnumerable<UsageBucket> Rows { get; init; }
    }

    /// <summary>仅合计已知数值，区分空区间、全部未知与明确为零。</summary>
    /// <param name="group">同一统计维度下的来源记录。</param>
    /// <returns>包含失败次数及总量缺失次数的汇总。</returns>
    private static TokenUsageSummary Sum(UsageGroup group)
    {
        var rows = group.Rows.ToArray();
        return new TokenUsageSummary
        {
            Calls = rows.Sum(r => r.Calls),
            Failures = rows.Sum(r => r.Failures),
            Input = rows.Length > 0 && rows.All(r => r.Input is null) ? null : rows.Sum(r => r.Input),
            Output = rows.Length > 0 && rows.All(r => r.Output is null) ? null : rows.Sum(r => r.Output),
            Total = rows.Length > 0 && rows.All(r => r.Total is null) ? null : rows.Sum(r => r.Total),
            Missing = rows.Sum(r => r.Missing)
        };
    }
}
