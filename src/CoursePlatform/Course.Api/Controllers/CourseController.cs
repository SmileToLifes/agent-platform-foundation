using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace AgentPlatform.Course.Api.Controllers;

/// <summary>课程查询。</summary>
[Route("api/v1/courses")]
public sealed class CourseController : ApiControllerBase
{
    /// <summary>保留课程列表占位协议，接入授权和存储前固定返回空列表。</summary>
    /// <returns>空列表。</returns>
    [HttpGet]
    public ApiResponse<IReadOnlyList<object>> List() => Success<IReadOnlyList<object>>(Array.Empty<object>());
}
