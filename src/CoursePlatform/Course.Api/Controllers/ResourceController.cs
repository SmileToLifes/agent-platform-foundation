using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace AgentPlatform.Course.Api.Controllers;

/// <summary>课程资源查询。</summary>
[Route("api/v1/resources")]
public sealed class ResourceController : ApiControllerBase
{
    /// <summary>保留课程资源列表占位协议，接入授权和存储前固定返回空列表。</summary>
    /// <returns>空列表。</returns>
    [HttpGet]
    public ApiResponse<IReadOnlyList<object>> List() => Success<IReadOnlyList<object>>(Array.Empty<object>());
}
