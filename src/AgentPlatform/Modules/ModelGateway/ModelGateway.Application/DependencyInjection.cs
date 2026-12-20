using Microsoft.Extensions.DependencyInjection;
using ModelGateway.Application.Contracts.IServices;
using ModelGateway.Application.Services;

namespace ModelGateway.Application;

/// <summary>模型网关应用服务的注册入口。</summary>
public static class DependencyInjection
{
    /// <summary>按作用域注册用量查询与记录服务，访问权限由宿主提供。</summary>
    /// <param name="services">宿主服务集合。</param>
    /// <returns>已注册模型网关应用服务的集合。</returns>
    public static IServiceCollection AddModelGatewayApplication(this IServiceCollection services) =>
        services.AddScoped<IUsageReportAppService, UsageReportAppService>()
            .AddScoped<IUsageRecordingAppService, UsageRecordingAppService>();
}
