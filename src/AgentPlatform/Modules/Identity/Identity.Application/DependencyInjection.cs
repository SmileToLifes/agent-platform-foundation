using Identity.Application.Contracts.IServices;
using Identity.Application.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Application;

/// <summary>身份应用服务装配。</summary>
public static class DependencyInjection
{
    /// <summary>注册密码保护与登录用例。</summary>
    /// <param name="services">服务集合。</param>
    /// <returns>服务集合。</returns>
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services) =>
        services.AddScoped<IPasswordHasher<string>, PasswordHasher<string>>()
            .AddScoped<IIdentityAppService, IdentityAppService>();
}
