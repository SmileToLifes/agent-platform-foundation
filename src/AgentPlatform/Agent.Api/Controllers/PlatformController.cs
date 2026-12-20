using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace AgentPlatform.Agent.Api.Controllers;

/// <summary>智能体宿主信息。</summary>
[Route("api/v1/platform")]
public sealed class PlatformController : ApiControllerBase
{
    /// <summary>列出规划模块，列表不代表各模块均已上线。</summary>
    /// <returns>平台名称与模块清单。</returns>
    [HttpGet]
    public ApiResponse<object> Get() => Success<object>(new
    {
        name = "agent-platform",
        status = "skeleton",
        modules = new[] { "dictionaries", "model", "agent", "workflow", "knowledge", "tool", "publish", "runtime" }
    });
}
