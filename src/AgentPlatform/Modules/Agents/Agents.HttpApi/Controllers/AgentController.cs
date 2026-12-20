using Agents.Application.Contracts.Dtos;
using Agents.Application.Contracts.IServices;
using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Agents.HttpApi.Controllers;

/// <summary>智能体查询。</summary>
[Route("api/v1/agents")]
public sealed class AgentController : ApiControllerBase
{
    /// <summary>当前用户的智能体应用服务。</summary>
    private readonly IAgentAppService _agents;

    /// <summary>绑定智能体查询。</summary>
    /// <param name="agents">作用域内的应用服务。</param>
    public AgentController(IAgentAppService agents) => _agents = agents;

    /// <summary>查询当前空间本人可见的智能体，无可用身份时返回空列表。</summary>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>已授权的智能体列表。</returns>
    [HttpGet(Name = "ListAgents")]
    public async Task<ApiResponse<IReadOnlyList<AgentDto>>> ListAsync(CancellationToken cancellationToken) =>
        Success(await _agents.ListAsync(cancellationToken));
}
