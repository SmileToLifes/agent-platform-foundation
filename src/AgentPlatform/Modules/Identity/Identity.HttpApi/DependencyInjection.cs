using Identity.HttpApi.Controllers;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.HttpApi;

/// <summary>模块控制器注册入口。</summary>
public static class DependencyInjection
{
    /// <summary>加载当前模块的公开业务控制器。</summary>
    /// <param name="builder">宿主控制器构建器。</param>
    /// <returns>已添加当前程序集的构建器。</returns>
    public static IMvcBuilder AddIdentityHttpApi(this IMvcBuilder builder) =>
        builder.AddApplicationPart(typeof(LoginController).Assembly);
}

