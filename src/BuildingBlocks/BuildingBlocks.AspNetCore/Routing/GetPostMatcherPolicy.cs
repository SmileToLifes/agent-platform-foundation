using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Matching;

namespace BuildingBlocks.AspNetCore.Routing;

/// <summary>只在已匹配路径的 POST 候选内选择原方法，不改写请求或跳过授权。</summary>
internal sealed class GetPostMatcherPolicy : MatcherPolicy, IEndpointSelectorPolicy
{
    /// <summary>多种写操作共享路径时由客户端指定原方法。</summary>
    private const string Header = "X-HTTP-Method-Override";

    /// <summary>原始请求方法匹配策略在端点选择阶段的执行顺序。</summary>
    public override int Order => 0;

    /// <summary>检查候选端点是否包含需要还原的原始请求方法。</summary>
    /// <param name="endpoints">当前路径匹配的端点。</param>
    /// <returns>至少一个端点携带原始方法元数据时返回真。</returns>
    public bool AppliesToEndpoints(IReadOnlyList<Endpoint> endpoints) =>
        endpoints.Any(endpoint => endpoint.Metadata.GetMetadata<OriginalHttpMethod>() != null);

    /// <summary>依据原始方法筛选同路径的写操作，拒绝无效或有歧义的选择。</summary>
    /// <param name="httpContext">当前请求上下文。</param>
    /// <param name="candidates">待筛选的候选端点。</param>
    /// <returns>端点筛选完成任务。</returns>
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
