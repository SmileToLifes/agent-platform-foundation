namespace BuildingBlocks.AspNetCore.Diagnostics;

/// <summary>服务上报的存活信息，不代表数据库等依赖已就绪。</summary>
public sealed class HealthStatus
{
    /// <summary>报告健康状态的服务名。</summary>
    public required string Service { get; init; }

    /// <summary>当前探针上报的服务状态。</summary>
    public required string Status { get; init; }

    /// <summary>生成健康响应时的 UTC 时间。</summary>
    public required DateTimeOffset UtcTime { get; init; }

    /// <summary>服务上报的版本号。</summary>
    public required string Version { get; init; }
}
