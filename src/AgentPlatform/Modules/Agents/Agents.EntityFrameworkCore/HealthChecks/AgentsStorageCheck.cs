using Agents.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Agents.EntityFrameworkCore.HealthChecks;

/// <summary>验证智能体主表和映射列可读，供宿主判断能否接收业务流量。</summary>
public sealed class AgentsStorageCheck : IHealthCheck
{
    /// <summary>待检查的智能体数据库上下文。</summary>
    private readonly AgentsDbContext _db;

    /// <summary>初始化AgentsStorageCheck。</summary>
    /// <param name="db">待检查的智能体数据库上下文。</param>
    public AgentsStorageCheck(AgentsDbContext db)
    {
        _db = db;
    }

    /// <summary>验证连接配置和主表读取权限，不加载业务记录。</summary>
    /// <param name="context">宿主传入的健康检查注册信息。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>未配置连接时返回不健康，查询异常由宿主健康检查框架处理。</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_db.Database.GetConnectionString()))
            return HealthCheckResult.Unhealthy();

        // 生成 LIMIT 0，验证表、映射列与 SELECT 权限，不读取业务行。
        await _db.Agents.AsNoTracking().OrderBy(a => a.Id).Take(0).ToListAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
