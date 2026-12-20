namespace BuildingBlocks.AspNetCore.Routing;

/// <summary>记录控制器声明的写操作，供受限部署在候选路由内消歧。</summary>
internal sealed class OriginalHttpMethod
{
    /// <summary>控制器原始的 HTTP 方法。</summary>
    public required string Method { get; init; }
}
