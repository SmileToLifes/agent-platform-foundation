using BuildingBlocks.AspNetCore.Constants;
using BuildingBlocks.AspNetCore.Options;
using BuildingBlocks.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.AspNetCore;

/// <summary>为 API 宿主注册强类型配置、控制器和部署级请求方法策略。</summary>
public static class DependencyInjection
{
    /// <summary>校验宿主配置并通过同一份启动选项构建业务路由。</summary>
    /// <param name="builder">宿主构建器。</param>
    /// <returns>供宿主继续加载业务控制器的 MVC 构建器。</returns>
    public static IMvcBuilder AddPlatformControllers(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddOptions<ApiOptions>()
            .BindConfiguration(ApiOptions.SectionName, settings => settings.ErrorOnUnknownConfiguration = true)
            .Validate(options => options.IsValid,
                $"{ApiOptions.MethodModeKey} 仅支持 {HttpMethodModes.Rest} 或 {HttpMethodModes.GetPostOnly}。")
            .ValidateOnStart();
        services.AddOptions<ServiceOptions>()
            .BindConfiguration(ServiceOptions.SectionName)
            .Validate(options => !string.IsNullOrWhiteSpace(options.Name), "Service:Name 必须是非空服务名称。")
            .ValidateOnStart();

        // 只有受限模式的控制器会带原方法元数据，标准路由不会进入消歧策略。
        services.AddSingleton<MatcherPolicy, GetPostMatcherPolicy>();
        services.AddOptions<MvcOptions>().Configure<IOptions<ApiOptions>>((mvc, api) =>
        {
            if (api.Value.IsGetPostOnly) mvc.Conventions.Add(new GetPostConvention());
        });
        return services.AddControllers();
    }
}
