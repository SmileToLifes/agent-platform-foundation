using Agents.Application.Contracts.Access;
using Agents.Application.Contracts.IServices;
using Dictionaries.Application.Contracts.Access;
using Dictionaries.Application.Contracts.IServices;
using Dictionaries.Domain.IServices;
using Microsoft.Extensions.DependencyInjection;
using ModelGateway.Application.Contracts.Access;
using ModelGateway.Application.Contracts.IServices;
using Xunit;

/// <summary>通过真实 API 宿主检查模块装配与生命周期。</summary>
public sealed partial class AgentsTests
{
    /// <summary>默认注册必须唯一，同一请求复用实例，不同请求独立解析。</summary>
    [Fact]
    public void AgentApiRegistersScopedServicesOnce()
    {
        using var host = CreateHost(new HostOptions { Connection = "" });
        using var first = host.Services.CreateScope();
        using var second = host.Services.CreateScope();
        Type[] contracts =
        [
            typeof(IAgentReadAccess), typeof(IDictionaryAccess), typeof(IUsageAccess),
            typeof(IAgentAppService), typeof(IDictionaryAppService), typeof(IDictionaryDomainService),
            typeof(IUsageReportAppService), typeof(IUsageRecordingAppService)
        ];
        foreach (var contract in contracts)
        {
            var instance = Assert.Single(first.ServiceProvider.GetServices(contract));
            Assert.Same(instance, first.ServiceProvider.GetRequiredService(contract));
            Assert.NotSame(instance, second.ServiceProvider.GetRequiredService(contract));
        }
    }
}
