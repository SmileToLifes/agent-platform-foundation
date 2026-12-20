using BuildingBlocks.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.AspNetCore;

/// <summary>为各 API 宿主统一注册控制器和部署级请求方法策略。</summary>
public static class DependencyInjection
{
    /// <summary>根据部署配置生成 REST 或仅 GET 和 POST 的业务路由表。</summary>
    /// <param name="builder">宿主构建器。</param>
    /// <returns>供宿主继续加载业务控制器的 MVC 构建器。</returns>
    /// <exception cref="InvalidOperationException">配置指定了未知模式。</exception>
    public static IMvcBuilder AddPlatformControllers(this WebApplicationBuilder builder)
    {
        var mode = builder.Configuration["Api:HttpMethodMode"] ?? "Rest";
        if (mode.Equals("Rest", StringComparison.OrdinalIgnoreCase))
            return builder.Services.AddControllers();
        if (!mode.Equals("GetPostOnly", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Api:HttpMethodMode 仅支持 Rest 或 GetPostOnly。");
        builder.Services.AddSingleton<MatcherPolicy, GetPostMatcherPolicy>();
        return builder.Services.AddControllers(options => options.Conventions.Add(new GetPostConvention()));
    }
}
