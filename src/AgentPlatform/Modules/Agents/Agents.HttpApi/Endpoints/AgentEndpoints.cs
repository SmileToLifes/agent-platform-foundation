using BuildingBlocks.AspNetCore.Api;
using Agents.Application.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Agents.HttpApi.Endpoints;

/// <summary>将管理端的智能体路由绑定到应用服务契约。</summary>
public static class AgentEndpoints
{
    /// <summary>在给定路由组下注册智能体列表查询。</summary>
    /// <param name="routes">管理 API 的版本化路由组。</param>
    public static void MapAgentEndpoints(this IEndpointRouteBuilder routes)
    {
        // 只返回当前工作空间内本人拥有的智能体。身份或权限不完整时返回空列表。
        routes.MapGet("/agents", async (IAgentAppService agents, HttpContext context, CancellationToken cancellationToken) =>
        {
            var data = await agents.ListAsync(cancellationToken);
            return Results.Ok(new ApiResponse<IReadOnlyList<AgentDto>>
            {
                Code = 0,
                Message = "success",
                Data = data,
                RequestId = RequestIdMiddleware.GetRequestId(context)
            });
        }).WithName("ListAgents");
    }
}
