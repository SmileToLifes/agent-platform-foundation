using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace AgentPlatform.Agent.Api.Controllers;

/// <summary>工作流查询。</summary>
[Route("api/v1/workflows")]
public sealed class WorkflowController : ApiControllerBase
{
    /// <summary>保留工作流列表占位协议，接入授权和存储前固定返回空列表。</summary>
    /// <returns>空列表。</returns>
    [HttpGet]
    public ApiResponse<IReadOnlyList<object>> List() => Success<IReadOnlyList<object>>(Array.Empty<object>());
}
