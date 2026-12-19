using BuildingBlocks.AspNetCore.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ModelGateway.Application.Contracts;

namespace ModelGateway.HttpApi;

/// <summary>提供工作空间管理用途的用量汇总接口。</summary>
public static class UsageEndpoints
{
    /// <summary>注册受权限约束的用量查询路由。</summary>
    /// <param name="routes">宿主的版本化 API 路由组。</param>
    public static void MapUsageEndpoints(this IEndpointRouteBuilder routes)
    {
        // UTC 日期含首尾，支持模型与智能体交叉筛选。无权返回 403，日期超限返回 400。
        routes.MapGet("/models/usage", async (DateOnly? from, DateOnly? through, Guid? modelId,
            Guid? agentId, IUsageReports reports, HttpContext context, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var id = RequestIdMiddleware.GetRequestId(context);
            try
            {
                var result = await reports.QueryAsync(new UsageReportRequest { From = from, Through = through, ModelId = modelId, AgentId = agentId }, cancellationToken);
                return result is null
                    ? Results.Json(new ApiResponse<UsageReportResult>
                    {
                        Code = 40301,
                        Message = "无用量查看权限",
                        RequestId = id
                    }, statusCode: 403)
                    : Results.Ok(new ApiResponse<UsageReportResult>
                    {
                        Code = 0,
                        Message = "success",
                        Data = result,
                        RequestId = id
                    });
            }
            catch (ArgumentOutOfRangeException ex) when (ex.ParamName == nameof(UsageReportRequest.Through))
            {
                return Results.BadRequest(new ApiResponse<UsageReportResult>
                {
                    Code = 40001,
                    Message = "请选择有效的日期范围，最多 366 天",
                    RequestId = id
                });
            }
        });
    }
}
