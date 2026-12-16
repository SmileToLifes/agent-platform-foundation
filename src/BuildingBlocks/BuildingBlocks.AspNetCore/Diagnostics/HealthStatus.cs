namespace BuildingBlocks.AspNetCore.Diagnostics;

/// <summary>服务上报的存活信息，不代表数据库等依赖已就绪。</summary>
/// <param name="Service">报告健康状态的服务名。</param>
/// <param name="Status">当前探针上报的服务状态。</param>
/// <param name="UtcTime">生成健康响应时的 UTC 时间。</param>
/// <param name="Version">服务上报的版本号。</param>
public sealed record HealthStatus(
    string Service,
    string Status,
    DateTimeOffset UtcTime,
    string Version);
