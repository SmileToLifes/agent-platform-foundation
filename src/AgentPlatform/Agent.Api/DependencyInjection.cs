using AgentPlatform.Agent.Api.Access;
using Agents.Application;
using Agents.Application.Contracts.Access;
using Agents.EntityFrameworkCore;
using Agents.Migrations.PostgreSql;
using Database.EntityFrameworkCore;
using Dictionaries.Application;
using Dictionaries.Application.Contracts.Access;
using Dictionaries.EntityFrameworkCore;
using Dictionaries.Migrations.PostgreSql;
using Identity.Application;
using Identity.Authentication;
using Identity.EntityFrameworkCore;
using Identity.Migrations.PostgreSql;
using ModelGateway.Application;
using ModelGateway.Application.Contracts.Access;
using ModelGateway.EntityFrameworkCore;
using ModelGateway.Migrations.PostgreSql;

namespace AgentPlatform.Agent.Api;

/// <summary>智能体 API 的业务模块装配入口。</summary>
internal static class DependencyInjection
{
    /// <summary>组合宿主身份、各模块的业务服务以及对应的持久化实现。</summary>
    /// <param name="services">宿主服务集合。</param>
    /// <param name="configuration">包含各模块连接与数据库提供程序配置的宿主配置。</param>
    /// <returns>已装配业务模块的服务集合。</returns>
    public static IServiceCollection AddAgentApiServices(this IServiceCollection services, IConfiguration configuration) =>
        services.AddAgentApiAccess()
            .AddIdentityApplication()
            .AddPlatformLogin(configuration)
            .AddAgentsApplication()
            .AddDictionariesApplication()
            .AddModelGatewayApplication()
            .AddAgentApiPersistence(configuration);

    /// <summary>从当前 HTTP 请求解析工作空间、主体及各模块的权限。</summary>
    /// <param name="services">宿主服务集合。</param>
    /// <returns>已绑定请求身份来源的服务集合。</returns>
    private static IServiceCollection AddAgentApiAccess(this IServiceCollection services) =>
        services.AddHttpContextAccessor()
            .AddScoped<IAgentReadAccess, AgentReadAccess>()
            .AddScoped<IDictionaryAccess, DictionaryAccess>()
            .AddScoped<IUsageAccess, UsageAccess>();



    /// <summary>为每个模块绑定独立的数据库上下文及迁移提供程序。</summary>
    /// <param name="services">宿主服务集合。</param>
    /// <param name="configuration">宿主数据库配置。</param>
    /// <returns>已配置模块存储的服务集合。</returns>
    private static IServiceCollection AddAgentApiPersistence(this IServiceCollection services, IConfiguration configuration) =>
        services.AddAgentsPersistence(new DatabaseRegistration<AgentsDbContext>
        {
            Configuration = configuration,
            Providers = [new AgentsPostgreSqlProvider()]
        }).AddIdentityPersistence(new DatabaseRegistration<IdentityDbContext>
        {
            Configuration = configuration,
            Providers = [new IdentityPostgreSqlProvider()]
        }).AddDictionaryPersistence(new DatabaseRegistration<DictionariesDbContext>
        {
            Configuration = configuration,
            Providers = [new DictionariesPostgreSqlProvider()]
        }).AddUsagePersistence(new DatabaseRegistration<ModelGatewayDbContext>
        {
            Configuration = configuration,
            Providers = [new ModelGatewayPostgreSqlProvider()]
        });
}
