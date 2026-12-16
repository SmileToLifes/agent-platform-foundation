using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.AspNetCore.Api;

/// <summary>沿用请求方的非空跟踪标识，缺失时使用宿主跟踪标识。</summary>
/// <param name="next">后续请求处理委托。</param>
public sealed class RequestIdMiddleware(RequestDelegate next)
{
    /// <summary>传递请求跟踪标识的 HTTP 请求头名称。</summary>
    public const string HeaderName = "X-Request-Id";

    /// <summary>将请求标识写入本次请求上下文和响应头，然后调用下游中间件。</summary>
    /// <param name="context">当前请求的 HTTP 上下文。</param>
    /// <returns>下游请求管道的处理任务。</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.Request.Headers.TryGetValue(HeaderName, out var requestedId)
            && !string.IsNullOrWhiteSpace(requestedId)
            ? requestedId.ToString()
            : context.TraceIdentifier;

        context.Items[HeaderName] = requestId;
        context.Response.Headers[HeaderName] = requestId;
        await next(context);
    }

    /// <summary>读取中间件保存的请求标识。</summary>
    /// <param name="context">当前请求的 HTTP 上下文。</param>
    /// <returns>已保存的标识，缺失时使用宿主的跟踪标识。</returns>
    public static string GetRequestId(HttpContext context) =>
        context.Items.TryGetValue(HeaderName, out var value) && value is string requestId
            ? requestId
            : context.TraceIdentifier;
}
