using BuildingBlocks.AspNetCore.Api;
using Microsoft.AspNetCore.Mvc;

namespace BuildingBlocks.AspNetCore.Controllers;

/// <summary>统一业务控制器的参数校验、响应格式和请求跟踪标识。</summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>沿用请求中间件返回给客户端的标识。</summary>
    protected string RequestId => RequestIdMiddleware.GetRequestId(HttpContext);

    /// <summary>封装使用平台标准响应的成功结果。</summary>
    /// <typeparam name="T">业务数据类型。</typeparam>
    /// <param name="data">已授权的响应内容。</param>
    /// <returns>携带请求标识的成功响应。</returns>
    protected ApiResponse<T> Success<T>(T data) => new()
    {
        Code = 0, Message = "success", Data = data, RequestId = RequestId
    };
}
