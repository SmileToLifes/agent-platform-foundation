using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Database.EntityFrameworkCore;

/// <summary>宿主装配模块数据库的必要参数。</summary>
/// <typeparam name="TContext">模块独占的数据库上下文。</typeparam>
public sealed record DatabaseRegistration<TContext> where TContext : DbContext
{
    /// <summary>由模块注册入口绑定的稳定名称。</summary>
    public string? Module { get; init; }

    /// <summary>宿主配置源。</summary>
    public required IConfiguration Configuration { get; init; }

    /// <summary>当前部署可用的提供程序。</summary>
    public required IReadOnlyList<IDatabaseProvider<TContext>> Providers { get; init; }
}
