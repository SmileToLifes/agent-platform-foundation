namespace BuildingBlocks.AspNetCore.Constants;

/// <summary>平台控制器支持的部署模式，新增模式需同时实现对应路由策略。</summary>
public static class HttpMethodModes
{
    /// <summary>使用控制器声明的原始 HTTP 方法。</summary>
    public const string Rest = "Rest";

    /// <summary>受限部署，将修改和删除操作统一通过 POST 接收。</summary>
    public const string GetPostOnly = "GetPostOnly";
}
