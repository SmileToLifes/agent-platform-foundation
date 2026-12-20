using Agents.Domain.IRepositories;
using Agents.EntityFrameworkCore.Repositories;
using Database.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Agents.EntityFrameworkCore;

/// <summary>智能体仓储及数据库上下文的注册入口。</summary>
public static class DependencyInjection
{
    /// <summary>注册智能体数据库上下文和同一作用域内的仓储实现。</summary>
    /// <param name="services">宿主的服务注册集合。</param>
    /// <param name="registration">模块配置与数据库适配器。</param>
    /// <returns>已添加持久化服务的依赖注入集合。</returns>
    public static IServiceCollection AddAgentsPersistence(this IServiceCollection services,
        DatabaseRegistration<AgentsDbContext> registration)
    {
        services.AddPlatformDbContext(registration with { Module = "Agents" });
        return services.AddScoped<IAgentRepository, AgentRepository>();
    }
}
