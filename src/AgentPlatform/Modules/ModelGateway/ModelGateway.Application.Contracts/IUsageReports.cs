namespace ModelGateway.Application.Contracts;

/// <summary>模型配置中心的用量读取契约。</summary>
public interface IUsageReports
{
    /// <summary>查询已授权工作空间内的模型调用。</summary>
    /// <param name="request">用量报表筛选条件。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>用量汇总，无权时为空。</returns>
    Task<UsageReportResult?> QueryAsync(UsageReportRequest request, CancellationToken cancellationToken);
}
