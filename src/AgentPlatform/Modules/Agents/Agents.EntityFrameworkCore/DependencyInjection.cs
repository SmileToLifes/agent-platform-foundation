using Agents.Domain.Repositories;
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
    /// <param name="configuration">包含平台默认值和模块覆盖项的配置源。</param>
    /// <param name="providers">宿主为此模块显式注册的数据库适配器集合。</param>
    /// <returns>已添加持久化服务的依赖注入集合。</returns>
    public static IServiceCollection AddAgentsPersistence(this IServiceCollection services,
        IConfiguration configuration, params IDatabaseProvider<AgentsDbContext>[] providers)
    {
        services.AddPlatformDbContext(configuration, "Agents", providers);
        return services.AddScoped<IAgentRepository, AgentRepository>();
    }
}
