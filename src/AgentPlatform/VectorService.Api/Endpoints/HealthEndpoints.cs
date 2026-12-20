using BuildingBlocks.AspNetCore.Options;
using Microsoft.Extensions.Options;
using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Diagnostics;

namespace AgentPlatform.VectorService.Api.Endpoints;

/// <summary>向量服务的基础设施探针。</summary>
internal static class HealthEndpoints
{
    /// <summary>保留现有探针协议，独立于业务控制器的方法配置。</summary>
    /// <param name="app">宿主路由入口。</param>
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        // 存活探针返回服务名、版本与 UTC 时间，不访问业务数据库。
        app.MapGet("/health/live", (HttpContext context, IOptions<ServiceOptions> service) =>
            Results.Ok(new ApiResponse<HealthStatus>
            {
                Code = 0,
                Message = "success",
                Data = new HealthStatus
                {
                    Service = service.Value.Name,
                    Status = "live",
                    UtcTime = DateTimeOffset.UtcNow,
                    Version = "0.1.0"
                },
                RequestId = RequestIdMiddleware.GetRequestId(context)
            }));
    }
}
