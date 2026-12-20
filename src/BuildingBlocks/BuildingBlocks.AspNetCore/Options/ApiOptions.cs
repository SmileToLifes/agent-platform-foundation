using BuildingBlocks.AspNetCore.Constants;

namespace BuildingBlocks.AspNetCore.Options;

/// <summary>启动时决定业务控制器的路由方法，切换模式需要重启。</summary>
public sealed class ApiOptions
{
    /// <summary>配置节点。</summary>
    public const string SectionName = "Api";

    /// <summary>代码和测试覆盖模式时使用的完整配置路径。</summary>
    public const string MethodModeKey = SectionName + ":" + nameof(HttpMethodMode);

    /// <summary>缺省沿用 REST 方法，支持不区分大小写的部署配置。</summary>
    public string HttpMethodMode { get; init; } = HttpMethodModes.Rest;

    /// <summary>当前配置是否需要将写操作转换为 POST。</summary>
    public bool IsGetPostOnly => string.Equals(HttpMethodMode, HttpMethodModes.GetPostOnly, StringComparison.OrdinalIgnoreCase);

    /// <summary>拒绝未知、空白或显式为空的模式。</summary>
    public bool IsValid => IsGetPostOnly || string.Equals(HttpMethodMode, HttpMethodModes.Rest, StringComparison.OrdinalIgnoreCase);
}
