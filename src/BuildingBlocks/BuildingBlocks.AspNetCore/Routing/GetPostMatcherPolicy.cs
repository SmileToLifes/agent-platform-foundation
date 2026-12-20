using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Matching;

namespace BuildingBlocks.AspNetCore.Routing;

/// <summary>只在已匹配路径的 POST 候选内选择原方法，不改写请求或跳过授权。</summary>
internal sealed class GetPostMatcherPolicy : MatcherPolicy, IEndpointSelectorPolicy
{
    /// <summary>多种写操作共享路径时由客户端指定原方法。</summary>
    private const string Header = "X-HTTP-Method-Override";

    /// <inheritdoc />
    public override int Order => 0;

    /// <inheritdoc />
    public bool AppliesToEndpoints(IReadOnlyList<Endpoint> endpoints) =>
        endpoints.Any(endpoint => endpoint.Metadata.GetMetadata<OriginalHttpMethod>() != null);

    /// <inheritdoc />
    public Task ApplyAsync(HttpContext httpContext, CandidateSet candidates)
    {
        if (!HttpMethods.IsPost(httpContext.Request.Method)) return Task.CompletedTask;
        var methods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < candidates.Count; i++)
        {
            if (candidates.IsValidCandidate(i) &&
                candidates[i].Endpoint.Metadata.GetMetadata<OriginalHttpMethod>() is { } original)
                methods.Add(original.Method);
        }
        if (methods.Count == 0) return Task.CompletedTask;

        // 保留原生 POST 的行为。多个转换后的写操作禁止靠声明顺序推断。
        string? selected = methods.Contains("POST") ? "POST" : methods.Count == 1 ? methods.Single() : null;
        if (httpContext.Request.Headers.TryGetValue(Header, out var values))
            selected = values.Count == 1 ? values[0]?.ToUpperInvariant() : null;
        if (selected is null || !methods.Contains(selected))
        {
            httpContext.SetEndpoint(InvalidMethod);
            return Task.CompletedTask;
        }
        for (var i = 0; i < candidates.Count; i++)
        {
            if (candidates.IsValidCandidate(i) &&
                candidates[i].Endpoint.Metadata.GetMetadata<OriginalHttpMethod>() is { } original &&
                original.Method != selected)
                candidates.SetValidity(i, false);
        }
        return Task.CompletedTask;
    }

    /// <summary>在绑定业务参数前拒绝缺失、有歧义或与当前路由不符的方法。</summary>
    private static readonly Endpoint InvalidMethod = new(
        context => Results.BadRequest(new { error = "invalid_http_method_override" }).ExecuteAsync(context),
        EndpointMetadataCollection.Empty, "Invalid HTTP method override");
}
