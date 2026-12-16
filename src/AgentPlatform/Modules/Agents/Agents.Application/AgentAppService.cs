using Agents.Application.Contracts;
using Agents.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Agents.Application;

/// <summary>检查读取范围后查询仓储，并将领域对象映射为列表项。</summary>
/// <param name="access">当前请求可用的智能体读取范围。</param>
/// <param name="repository">按范围查询智能体的领域仓储。</param>
internal sealed class AgentAppService(IAgentReadAccess access, IAgentRepository repository) : IAgentAppService
{
    /// <summary>查询当前主体在获准工作空间内拥有的智能体。</summary>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>可见智能体列表，无有效读取范围时返回空列表并跳过仓储查询。</returns>
    public async Task<IReadOnlyList<AgentDto>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var scope = access.Current;
        if (scope is null || scope.WorkspaceId == Guid.Empty || scope.OwnerId == Guid.Empty)
            return [];

        var agents = await repository.ListOwnedAsync(scope.WorkspaceId, scope.OwnerId, cancellationToken);
        return agents.Select(a => new AgentDto(a.Id, a.Code, a.Name, a.Status)).ToArray();
    }
}

/// <summary>智能体应用服务的宿主装配入口。</summary>
public static class DependencyInjection
{
    /// <summary>按请求作用域绑定智能体应用服务与其契约。</summary>
    /// <param name="services">宿主的服务注册集合。</param>
    /// <returns>已添加应用服务的依赖注入集合。</returns>
    public static IServiceCollection AddAgentsApplication(this IServiceCollection services) =>
        services.AddScoped<IAgentAppService, AgentAppService>();
}
