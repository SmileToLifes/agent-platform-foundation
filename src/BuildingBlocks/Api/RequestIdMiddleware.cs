using Microsoft.AspNetCore.Http;

namespace AgentPlatform.BuildingBlocks.Api;

public sealed class RequestIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Request-Id";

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

    public static string GetRequestId(HttpContext context) =>
        context.Items.TryGetValue(HeaderName, out var value) && value is string requestId
            ? requestId
            : context.TraceIdentifier;
}
