using Agents.Application.Contracts.IServices;
using Agents.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Agents.Application;

/// <summary>智能体应用服务的宿主装配入口。</summary>
public static class DependencyInjection
{
    /// <summary>按请求作用域绑定智能体应用服务与其契约。</summary>
    /// <param name="services">宿主的服务注册集合。</param>
    /// <returns>已添加应用服务的依赖注入集合。</returns>
    public static IServiceCollection AddAgentsApplication(this IServiceCollection services) =>
        services.AddScoped<IAgentAppService, AgentAppService>();
}
