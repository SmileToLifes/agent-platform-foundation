using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace AgentPlatform.Course.Api.Controllers;

/// <summary>课程平台信息。</summary>
[Route("api/v1/platform")]
public sealed class PlatformController : ApiControllerBase
{
    /// <summary>列出规划模块，列表不代表各模块均已上线。</summary>
    /// <returns>平台名称与模块清单。</returns>
    [HttpGet]
    public ApiResponse<object> Get() => Success<object>(new
    {
        name = "course-platform",
        status = "skeleton",
        modules = new[] { "course", "resource", "review", "learning", "statistics", "integration" }
    });
}
